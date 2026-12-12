using ComMP.Domain.Audit;
using ComMP.Domain.Courses;
using ComMP.Domain.Events;
using ComMP.Domain.Finance;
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
    DbSet<ComMP.Domain.Content.MediaAsset> MediaAssets { get; }

    DbSet<ComMP.Domain.Content.ContentItem> ContentItems { get; }

    DbSet<ComMP.Domain.Content.ChannelVariant> ChannelVariants { get; }

    DbSet<ComMP.Domain.Content.PublicationRecord> PublicationRecords { get; }

    DbSet<CommunityEvent> Events { get; }
    DbSet<EventRegistration> EventRegistrations { get; }
    DbSet<Course> Courses { get; }
    DbSet<CourseEnrolment> CourseEnrolments { get; }
    DbSet<FinancialAccount> FinancialAccounts { get; }
    DbSet<FinancialPurpose> FinancialPurposes { get; }
    DbSet<DuesPlan> DuesPlans { get; }
    DbSet<Obligation> Obligations { get; }
    DbSet<PaymentAttempt> PaymentAttempts { get; }
    DbSet<PaymentTransaction> PaymentTransactions { get; }
    DbSet<PaymentAllocation> PaymentAllocations { get; }
    DbSet<WebhookDelivery> WebhookDeliveries { get; }

    /// <summary>Used to reset tracked state before retrying after a concurrency conflict.</summary>
    Microsoft.EntityFrameworkCore.ChangeTracking.ChangeTracker ChangeTracker { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
