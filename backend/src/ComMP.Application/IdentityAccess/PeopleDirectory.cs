using ComMP.Application.Common;
using ComMP.Application.Organization;
using ComMP.Domain.IdentityAccess;
using Microsoft.EntityFrameworkCore;

// EF translates string.ToLower() to SQL lower(); culture overloads are not translatable.
#pragma warning disable CA1304, CA1311

namespace ComMP.Application.IdentityAccess;

public sealed record PersonSummaryDto(Guid Id, string DisplayName, bool HasAccount, IReadOnlyList<string> Relationships, IReadOnlyList<string> Roles);

/// <summary>
/// Minimal staff list of people for access administration (slice B). Branch-scoped admins see
/// people whose relationship defaults to one of their branches. Slice C replaces it with full search.
/// </summary>
public sealed class PeopleDirectory(IAppDbContext db, AccessService access, OrganizationContext org)
{
    public async Task<IReadOnlyList<PersonSummaryDto>> ListAsync(string? search, CancellationToken ct)
    {
        var organizationId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        var branches = await access.BranchesWithAsync(Permissions.RolesManage, organizationId, ct).ConfigureAwait(false);
        if (branches is { Count: 0 })
        {
            throw new ForbiddenException(Permissions.RolesManage);
        }

        var people = db.People.AsNoTracking();
        if (branches is not null)
        {
            people = people.Where(p => db.Memberships.Any(m => m.PersonId == p.Id && m.DefaultBranchId != null && branches.Contains(m.DefaultBranchId.Value)));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim().ToLowerInvariant()}%";
            people = people.Where(p => EF.Functions.Like((p.GivenName + " " + p.FamilyName).ToLower(), term));
        }

        var rows = await people.OrderBy(p => p.GivenName).ThenBy(p => p.FamilyName).Take(200)
            .Select(p => new
            {
                p.Id,
                Name = p.GivenName + " " + p.FamilyName,
                HasAccount = db.UserAccounts.Any(a => a.PersonId == p.Id),
                Relationships = db.Memberships.Where(m => m.PersonId == p.Id && m.State != RelationshipState.Ended)
                    .Select(m => new { m.Type, m.SubOrganizationId }).ToList(),
                Roles = db.RoleAssignments.Where(a => a.PersonId == p.Id && a.RevokedAtUtc == null).Select(a => a.Role).ToList(),
            })
            .ToListAsync(ct).ConfigureAwait(false);

        return rows.Select(r => new PersonSummaryDto(
            r.Id, r.Name, r.HasAccount,
            r.Relationships.Select(m => m.SubOrganizationId is null ? m.Type.ToString() : $"{m.Type} (sub-org)").ToList(),
            r.Roles.Select(x => x.ToString()).Distinct().ToList())).ToList();
    }
}
