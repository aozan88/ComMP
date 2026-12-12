using ComMP.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Application.Organization;

public sealed record BranchDto(Guid Id, string Name, string Slug, string? City);

public sealed record SubOrganizationDto(Guid Id, string Name, string Slug);

public sealed record OrganizationStructureDto(
    Guid Id,
    string Name,
    string Slug,
    string TimeZone,
    IReadOnlyList<BranchDto> Branches,
    IReadOnlyList<SubOrganizationDto> SubOrganizations);

public sealed class OrganizationQueries(IAppDbContext db, OrganizationContext org)
{
    /// <summary>Public structure: names only, no people.</summary>
    public async Task<OrganizationStructureDto> StructureAsync(CancellationToken ct)
    {
        var id = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        var o = await db.Organizations.AsNoTracking().SingleAsync(x => x.Id == id, ct).ConfigureAwait(false);
        var branches = await db.Branches.AsNoTracking().Where(b => b.OrganizationId == id).OrderBy(b => b.Name)
            .Select(b => new BranchDto(b.Id, b.Name, b.Slug, b.City)).ToListAsync(ct).ConfigureAwait(false);
        var subs = await db.SubOrganizations.AsNoTracking().Where(s => s.OrganizationId == id).OrderBy(s => s.Name)
            .Select(s => new SubOrganizationDto(s.Id, s.Name, s.Slug)).ToListAsync(ct).ConfigureAwait(false);
        return new OrganizationStructureDto(o.Id, o.Name, o.Slug, o.TimeZone, branches, subs);
    }
}
