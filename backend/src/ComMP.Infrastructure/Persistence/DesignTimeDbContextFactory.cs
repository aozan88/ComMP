using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ComMP.Infrastructure.Persistence;

/// <summary>Used by <c>dotnet ef migrations add</c>; it never connects.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<CommpDbContext>
{
    public CommpDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<CommpDbContext>()
            .UseNpgsql("Host=localhost;Database=design_time_only", npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", CommpDbContext.Schema))
            .Options;
        return new CommpDbContext(options);
    }
}
