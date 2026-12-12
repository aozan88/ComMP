using ComMP.Domain.Platform;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Infrastructure.Persistence;

public sealed class CommpDbContext(DbContextOptions<CommpDbContext> options) : DbContext(options)
{
    public const string Schema = "commp";

    public DbSet<ProductInstance> ProductInstances => Set<ProductInstance>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CommpDbContext).Assembly);
    }
}
