using ComMP.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Application.Organization;

/// <summary>
/// Each deployment serves one organization (O-1). Resolves it once per request.
/// </summary>
public sealed class OrganizationContext(IAppDbContext db)
{
    private Guid? _organizationId;

    public async Task<Guid> OrganizationIdAsync(CancellationToken ct)
    {
        _organizationId ??= await db.Organizations.AsNoTracking().Select(o => (Guid?)o.Id).SingleOrDefaultAsync(ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Organization (run the seed command)");
        return _organizationId.Value;
    }
}
