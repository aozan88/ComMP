using ComMP.Domain.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ComMP.Infrastructure.Persistence.Configurations;

internal sealed class ProductInstanceConfiguration : IEntityTypeConfiguration<ProductInstance>
{
    public void Configure(EntityTypeBuilder<ProductInstance> builder)
    {
        builder.ToTable("product_instance");
        builder.HasKey(x => x.ProductId);
        builder.Property(x => x.ProductId).HasColumnName("product_id").HasMaxLength(64);
        builder.Property(x => x.ClaimedAtUtc).HasColumnName("claimed_at_utc");
    }
}
