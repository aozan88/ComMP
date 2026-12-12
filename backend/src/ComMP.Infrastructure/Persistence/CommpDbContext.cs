using ComMP.Application.Common;
using ComMP.Domain.Audit;
using ComMP.Domain.Content;
using ComMP.Domain.Courses;
using ComMP.Domain.Events;
using ComMP.Domain.Finance;
using ComMP.Domain.IdentityAccess;
using ComMP.Domain.Organization;
using ComMP.Domain.People;
using ComMP.Domain.Platform;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Infrastructure.Persistence;

public sealed class CommpDbContext(DbContextOptions<CommpDbContext> options) : DbContext(options), IAppDbContext
{
    public const string Schema = "commp";

    public DbSet<ProductInstance> ProductInstances => Set<ProductInstance>();
    public DbSet<OrganizationUnit> Organizations => Set<OrganizationUnit>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<SubOrganization> SubOrganizations => Set<SubOrganization>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<FollowUp> FollowUps => Set<FollowUp>();
    public DbSet<PrivacyNoticeAcknowledgement> PrivacyNoticeAcknowledgements => Set<PrivacyNoticeAcknowledgement>();
    public DbSet<ConsentRecord> ConsentRecords => Set<ConsentRecord>();
    public DbSet<ContactPoint> ContactPoints => Set<ContactPoint>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<OrganizationMembership> Memberships => Set<OrganizationMembership>();
    public DbSet<ScopedRoleAssignment> RoleAssignments => Set<ScopedRoleAssignment>();
    public DbSet<BranchAccess> BranchAccesses => Set<BranchAccess>();
    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<CommunityEvent> Events => Set<CommunityEvent>();
    public DbSet<EventRegistration> EventRegistrations => Set<EventRegistration>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseEnrolment> CourseEnrolments => Set<CourseEnrolment>();
    public DbSet<FinancialAccount> FinancialAccounts => Set<FinancialAccount>();
    public DbSet<FinancialPurpose> FinancialPurposes => Set<FinancialPurpose>();
    public DbSet<DuesPlan> DuesPlans => Set<DuesPlan>();
    public DbSet<Obligation> Obligations => Set<Obligation>();
    public DbSet<PaymentAttempt> PaymentAttempts => Set<PaymentAttempt>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();
    public DbSet<WebhookDelivery> WebhookDeliveries => Set<WebhookDelivery>();
    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();
    public DbSet<ContentItem> ContentItems => Set<ContentItem>();
    public DbSet<ChannelVariant> ChannelVariants => Set<ChannelVariant>();
    public DbSet<PublicationRecord> PublicationRecords => Set<PublicationRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CommpDbContext).Assembly);
        SnakeCase.Apply(modelBuilder);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        // Enums are stored by name so the database stays readable and reordering cannot corrupt data.
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(32);
    }
}
