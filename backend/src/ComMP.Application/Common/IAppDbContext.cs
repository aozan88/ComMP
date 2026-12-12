using ComMP.Domain.Audit;
using ComMP.Domain.IdentityAccess;
using ComMP.Domain.Organization;
using ComMP.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Application.Common;

/// <summary>
/// The unit of work the use cases query and change. Implemented by the EF Core context in
/// Infrastructure; queries stay explicit and scope-aware (D-13, D-30).
/// </summary>
public interface IAppDbContext
{
    DbSet<OrganizationUnit> Organizations { get; }
    DbSet<Branch> Branches { get; }
    DbSet<SubOrganization> SubOrganizations { get; }
    DbSet<Person> People { get; }
    DbSet<ContactPoint> ContactPoints { get; }
    DbSet<FollowUp> FollowUps { get; }
    DbSet<PrivacyNoticeAcknowledgement> PrivacyNoticeAcknowledgements { get; }
    DbSet<ConsentRecord> ConsentRecords { get; }
    DbSet<UserAccount> UserAccounts { get; }
    DbSet<OrganizationMembership> Memberships { get; }
    DbSet<ScopedRoleAssignment> RoleAssignments { get; }
    DbSet<BranchAccess> BranchAccesses { get; }
    DbSet<OtpChallenge> OtpChallenges { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<AuditEvent> AuditEvents { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
