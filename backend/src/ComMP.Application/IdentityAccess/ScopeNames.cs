using ComMP.Application.Common;
using ComMP.Domain.IdentityAccess;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Application.IdentityAccess;

/// <summary>Resolves display names of scopes, cached per request.</summary>
public sealed class ScopeNames(IAppDbContext db)
{
    private readonly Dictionary<(ScopeKind, Guid), string> _cache = [];

    public async Task<string> NameAsync(ScopeKind kind, Guid id, CancellationToken ct)
    {
        if (_cache.TryGetValue((kind, id), out var cached))
        {
            return cached;
        }

        var name = kind switch
        {
            ScopeKind.Organization => await db.Organizations.Where(x => x.Id == id).Select(x => x.Name).FirstOrDefaultAsync(ct).ConfigureAwait(false),
            ScopeKind.Branch => await db.Branches.Where(x => x.Id == id).Select(x => x.Name).FirstOrDefaultAsync(ct).ConfigureAwait(false),
            ScopeKind.SubOrganization => await db.SubOrganizations.Where(x => x.Id == id).Select(x => x.Name).FirstOrDefaultAsync(ct).ConfigureAwait(false),
            _ => null,
        } ?? $"{kind} {id.ToString()[..8]}";
        _cache[(kind, id)] = name;
        return name;
    }

    /// <summary>Checks that a scope id exists in the organization; returns the access scope it denotes.</summary>
    public async Task<AccessScope> ResolveAsync(Guid organizationId, ScopeKind kind, Guid scopeId, CancellationToken ct)
    {
        var exists = kind switch
        {
            ScopeKind.Organization => scopeId == organizationId,
            ScopeKind.Branch => await db.Branches.AnyAsync(b => b.Id == scopeId && b.OrganizationId == organizationId, ct).ConfigureAwait(false),
            ScopeKind.SubOrganization => await db.SubOrganizations.AnyAsync(s => s.Id == scopeId && s.OrganizationId == organizationId, ct).ConfigureAwait(false),
            // Courses and events arrive in slice D; their scopes are accepted by id until then.
            ScopeKind.Course or ScopeKind.Event => scopeId != Guid.Empty,
            _ => false,
        };
        if (!exists)
        {
            throw new NotFoundException($"{kind} scope");
        }

        return kind switch
        {
            ScopeKind.Organization => AccessScope.Organization(organizationId),
            ScopeKind.Branch => AccessScope.Branch(organizationId, scopeId),
            ScopeKind.SubOrganization => AccessScope.SubOrganization(organizationId, scopeId),
            ScopeKind.Course => new AccessScope(organizationId, CourseId: scopeId),
            _ => new AccessScope(organizationId, EventId: scopeId),
        };
    }
}
