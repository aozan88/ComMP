using ComMP.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ComMP.Infrastructure.Persistence.Configurations;

internal sealed class OrganizationUnitConfiguration : IEntityTypeConfiguration<OrganizationUnit>
{
    public void Configure(EntityTypeBuilder<OrganizationUnit> b)
    {
        b.ToTable("organization");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Slug).HasMaxLength(64);
        b.Property(x => x.TimeZone).HasMaxLength(64);
        b.HasIndex(x => x.Slug).IsUnique();
    }
}

internal sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> b)
    {
        b.ToTable("branch");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Slug).HasMaxLength(64);
        b.Property(x => x.City).HasMaxLength(200);
        b.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        b.HasOne<OrganizationUnit>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SubOrganizationConfiguration : IEntityTypeConfiguration<SubOrganization>
{
    public void Configure(EntityTypeBuilder<SubOrganization> b)
    {
        b.ToTable("sub_organization");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Slug).HasMaxLength(64);
        b.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        b.HasOne<OrganizationUnit>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}
