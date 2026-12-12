using System.Net;
using System.Net.Http.Json;
using ComMP.Api.Endpoints;
using ComMP.Application.Audit;
using ComMP.Application.IdentityAccess;
using ComMP.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace ComMP.IntegrationTests;

/// <summary>
/// Slice B gate (ROADMAP Milestone 1): relationship ≠ permission, branch-scoped administration,
/// auditable context switching. Every rule has an allowed and a denied case.
/// </summary>
public sealed class AccessTests(AfApi api) : IClassFixture<AfApi>, IAsyncLifetime
{
    private const string Ayse = "ayse@af.example.test";      // AF Member + GEA Volunteer, no roles
    private const string Zeynep = "zeynep@af.example.test";  // Editor (organization)
    private const string Mehmet = "mehmet@af.example.test";  // BranchAdmin Eskişehir
    private const string Elif = "elif@af.example.test";      // OrgAdmin
    private const string Sysadmin = "sysadmin@af.example.test";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Guid Org => api.SeedId("organization", "aktiffelsefe");

    private Guid Eskisehir => api.SeedId("branch", "eskisehir");

    private Guid Gea => api.SeedId("suborg", "gea");

    /// <summary>A second branch that exists only in tests, to prove branch scoping.</summary>
    private Guid OtherBranch => api.SeedId("branch", "test-other");

    public async ValueTask InitializeAsync() =>
        await api.WithDbAsync(async db =>
        {
            if (!await db.Branches.AnyAsync(b => b.Id == OtherBranch, Ct))
            {
                db.Branches.Add(new Branch(OtherBranch, Org, "Test Şubesi", "test-other", null));
            }
        });

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Member_and_volunteer_has_no_permissions_but_an_editor_can_edit_content()
    {
        using var ayse = await api.SignInAsync(Ayse);
        using var zeynep = await api.SignInAsync(Zeynep);

        var ayseMe = (await ayse.GetFromJsonAsync<MeDto>("/api/me", Ct))!;
        var zeynepMe = (await zeynep.GetFromJsonAsync<MeDto>("/api/me", Ct))!;

        Assert.Equal(2, ayseMe.Relationships.Count);
        Assert.DoesNotContain(Domain.IdentityAccess.Permissions.ContentEdit, ayseMe.PermissionsInActiveBranch);
        Assert.Empty(ayseMe.PermissionsInActiveBranch);
        Assert.Contains(Domain.IdentityAccess.Permissions.ContentEdit, zeynepMe.PermissionsInActiveBranch);
    }

    [Fact]
    public async Task Member_cannot_use_access_administration()
    {
        using var ayse = await api.SignInAsync(Ayse);
        var target = await api.NewPersonAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await ayse.GetAsync("/api/admin/people", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ayse.PostAsJsonAsync("/api/admin/role-assignments",
            new GrantRoleRequest(target, "Editor", "SubOrganization", Gea, null), Ct)).StatusCode);
    }

    [Fact]
    public async Task Branch_admin_grants_in_own_branch_and_is_denied_in_another_branch()
    {
        using var mehmet = await api.SignInAsync(Mehmet);
        var target = await api.NewPersonAsync();

        var own = await mehmet.PostAsJsonAsync("/api/admin/role-assignments", new GrantRoleRequest(target, "Instructor", "Branch", Eskisehir, null), Ct);
        var other = await mehmet.PostAsJsonAsync("/api/admin/role-assignments", new GrantRoleRequest(target, "Instructor", "Branch", OtherBranch, null), Ct);

        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, other.StatusCode);
    }

    [Fact]
    public async Task Branch_admin_cannot_grant_roles_above_its_bundle()
    {
        using var mehmet = await api.SignInAsync(Mehmet);
        var target = await api.NewPersonAsync();

        var response = await mehmet.PostAsJsonAsync("/api/admin/role-assignments", new GrantRoleRequest(target, "BranchAdmin", "Branch", Eskisehir, null), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Nobody_grants_a_role_to_themselves()
    {
        using var elif = await api.SignInAsync(Elif);
        var me = (await elif.GetFromJsonAsync<MeDto>("/api/me", Ct))!;

        var response = await elif.PostAsJsonAsync("/api/admin/role-assignments", new GrantRoleRequest(me.PersonId, "Finance", "Organization", Org, null), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Org_admin_grants_anywhere_revokes_and_both_are_audited()
    {
        using var elif = await api.SignInAsync(Elif);
        var target = await api.NewPersonAsync();

        var granted = await elif.PostAsJsonAsync("/api/admin/role-assignments", new GrantRoleRequest(target, "EventManager", "Branch", OtherBranch, null), Ct);
        Assert.Equal(HttpStatusCode.OK, granted.StatusCode);
        var assignment = (await granted.Content.ReadFromJsonAsync<RoleAssignmentDto>(Ct))!;

        var duplicate = await elif.PostAsJsonAsync("/api/admin/role-assignments", new GrantRoleRequest(target, "EventManager", "Branch", OtherBranch, null), Ct);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await elif.DeleteAsync($"/api/admin/role-assignments/{assignment.Id}", Ct)).StatusCode);

        var audit = (await elif.GetFromJsonAsync<List<AuditEventDto>>("/api/admin/audit?take=50", Ct))!;
        Assert.Contains(audit, e => e.Action == "role.granted" && e.EntityId == assignment.Id && e.ActorName == "Elif Örnekoğlu");
        Assert.Contains(audit, e => e.Action == "role.revoked" && e.EntityId == assignment.Id);
    }

    [Fact]
    public async Task Org_admin_cannot_grant_owner_or_sysadmin()
    {
        using var elif = await api.SignInAsync(Elif);
        var target = await api.NewPersonAsync();

        foreach (var role in new[] { "Owner", "Sysadmin", "OrgAdmin" })
        {
            var response = await elif.PostAsJsonAsync("/api/admin/role-assignments", new GrantRoleRequest(target, role, "Organization", Org, null), Ct);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }

    [Fact]
    public async Task Role_cannot_be_assigned_at_a_scope_it_does_not_allow()
    {
        using var elif = await api.SignInAsync(Elif);
        var target = await api.NewPersonAsync();

        var response = await elif.PostAsJsonAsync("/api/admin/role-assignments", new GrantRoleRequest(target, "BranchAdmin", "Organization", Org, null), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Sysadmin_gets_no_access_to_people()
    {
        using var sysadmin = await api.SignInAsync(Sysadmin);
        var me = (await sysadmin.GetFromJsonAsync<MeDto>("/api/me", Ct))!;

        Assert.Equal(HttpStatusCode.Forbidden, (await sysadmin.GetAsync("/api/admin/people", Ct)).StatusCode);
        var permissions = me.Roles.Select(r => r.Role).ToList();
        Assert.Equal(["Sysadmin"], permissions);
    }

    [Fact]
    public async Task Context_switch_is_limited_to_authorized_branches_and_audited()
    {
        using var mehmet = await api.SignInAsync(Mehmet);
        using var elif = await api.SignInAsync(Elif);

        // Mehmet's authority ends at Eskişehir.
        Assert.Equal(HttpStatusCode.Forbidden, (await mehmet.PutAsJsonAsync("/api/me/context", new SwitchBranchRequest(OtherBranch), Ct)).StatusCode);

        // Elif is organization-wide: she may switch, and the switch is audited. Her default branch is unchanged.
        var switched = await elif.PutAsJsonAsync("/api/me/context", new SwitchBranchRequest(OtherBranch), Ct);
        Assert.Equal(HttpStatusCode.OK, switched.StatusCode);
        var me = (await switched.Content.ReadFromJsonAsync<MeDto>(Ct))!;
        Assert.Equal(OtherBranch, me.ActiveBranchId);
        Assert.Contains(me.Relationships, r => r.DefaultBranchId == Eskisehir);

        var audit = (await elif.GetFromJsonAsync<List<AuditEventDto>>("/api/admin/audit?take=20", Ct))!;
        Assert.Contains(audit, e => e.Action == "context.switched" && e.EntityId == OtherBranch && e.ActiveBranchId == Eskisehir);

        (await elif.PutAsJsonAsync("/api/me/context", new SwitchBranchRequest(Eskisehir), Ct)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Branch_access_grant_lets_a_member_switch_and_cannot_be_self_granted()
    {
        using var mehmet = await api.SignInAsync(Mehmet);
        using var elif = await api.SignInAsync(Elif);
        var mehmetId = api.SeedId("person", "mehmet");

        Assert.Equal(HttpStatusCode.Forbidden, (await mehmet.PostAsJsonAsync("/api/admin/branch-access", new GrantBranchAccessRequest(mehmetId, OtherBranch), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await elif.PostAsJsonAsync("/api/admin/branch-access", new GrantBranchAccessRequest(mehmetId, OtherBranch), Ct)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await mehmet.PutAsJsonAsync("/api/me/context", new SwitchBranchRequest(OtherBranch), Ct)).StatusCode);
        // Branch access is context, not authority: Mehmet still cannot administer the other branch.
        var target = await api.NewPersonAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await mehmet.PostAsJsonAsync("/api/admin/role-assignments",
            new GrantRoleRequest(target, "Instructor", "Branch", OtherBranch, null), Ct)).StatusCode);

        (await mehmet.PutAsJsonAsync("/api/me/context", new SwitchBranchRequest(Eskisehir), Ct)).EnsureSuccessStatusCode();
        await api.WithDbAsync(async db =>
        {
            foreach (var grant in await db.BranchAccesses.Where(b => b.PersonId == mehmetId && b.RevokedAtUtc == null).ToListAsync(Ct))
            {
                grant.Revoke(DateTimeOffset.UtcNow);
            }
        });
    }

    [Fact]
    public async Task Branch_admin_sees_only_people_of_its_branch()
    {
        using var mehmet = await api.SignInAsync(Mehmet);
        var people = (await mehmet.GetFromJsonAsync<List<PersonSummaryDto>>("/api/admin/people", Ct))!;

        Assert.Contains(people, p => p.DisplayName == "Ayşe Demo");
        Assert.DoesNotContain(people, p => p.DisplayName == "Sistem Yönetici"); // no relationship in Eskişehir
    }
}
