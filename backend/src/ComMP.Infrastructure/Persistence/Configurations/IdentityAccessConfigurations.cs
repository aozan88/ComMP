using ComMP.Domain.IdentityAccess;
using ComMP.Domain.Organization;
using ComMP.Domain.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ComMP.Infrastructure.Persistence.Configurations;

internal sealed class UserAccountConfiguration : IEntityTypeConfiguration<UserAccount>
{
    public void Configure(EntityTypeBuilder<UserAccount> b)
    {
        b.ToTable("user_account");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.LoginContact).HasMaxLength(254);
        b.HasIndex(x => x.LoginContact).IsUnique();
        b.HasIndex(x => x.PersonId).IsUnique();
        b.HasOne<Person>().WithMany().HasForeignKey(x => x.PersonId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.ActiveBranchId).OnDelete(DeleteBehavior.SetNull);
        b.Ignore(x => x.IsActive);
    }
}

internal sealed class OrganizationMembershipConfiguration : IEntityTypeConfiguration<OrganizationMembership>
{
    public void Configure(EntityTypeBuilder<OrganizationMembership> b)
    {
        b.ToTable("organization_membership");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.PersonId, x.OrganizationId, x.SubOrganizationId, x.Type });
        b.HasIndex(x => x.DefaultBranchId);
        b.HasOne<Person>().WithMany().HasForeignKey(x => x.PersonId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<OrganizationUnit>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<SubOrganization>().WithMany().HasForeignKey(x => x.SubOrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.DefaultBranchId).OnDelete(DeleteBehavior.Restrict);
        b.Ignore(x => x.IsActive);
    }
}

internal sealed class ScopedRoleAssignmentConfiguration : IEntityTypeConfiguration<ScopedRoleAssignment>
{
    public void Configure(EntityTypeBuilder<ScopedRoleAssignment> b)
    {
        b.ToTable("scoped_role_assignment");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => x.PersonId);
        b.HasIndex(x => new { x.ScopeKind, x.ScopeId });
        b.HasOne<Person>().WithMany().HasForeignKey(x => x.PersonId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<OrganizationUnit>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class BranchAccessConfiguration : IEntityTypeConfiguration<BranchAccess>
{
    public void Configure(EntityTypeBuilder<BranchAccess> b)
    {
        b.ToTable("branch_access");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.PersonId, x.BranchId });
        b.HasOne<Person>().WithMany().HasForeignKey(x => x.PersonId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class OtpChallengeConfiguration : IEntityTypeConfiguration<OtpChallenge>
{
    public void Configure(EntityTypeBuilder<OtpChallenge> b)
    {
        b.ToTable("otp_challenge");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ContactHash).HasMaxLength(64);
        b.Property(x => x.CodeHash).HasMaxLength(64);
        b.HasIndex(x => new { x.ContactHash, x.CreatedAtUtc });
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> b)
    {
        b.ToTable("refresh_token");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.TokenHash).HasMaxLength(64);
        b.Property(x => x.Client).HasMaxLength(16);
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasIndex(x => x.FamilyId);
        b.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.UserAccountId).OnDelete(DeleteBehavior.Cascade);
    }
}
