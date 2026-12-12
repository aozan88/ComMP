using ComMP.Application.Platform;
using ComMP.Domain.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ComMP.Infrastructure.Persistence;

/// <summary>
/// Applies migrations with the owner role, claims the database for this product,
/// and grants the runtime role data privileges (no DDL) on the schema.
/// </summary>
public sealed partial class DatabaseMigrator(
    IConfiguration configuration,
    IOptions<ProductOptions> product,
    IOptions<DatabaseOptions> database,
    TimeProvider clock,
    ILogger<DatabaseMigrator> logger)
{
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        var connectionString = configuration.GetConnectionString("Migrations");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:Migrations is not configured.");
        }

        var options = new DbContextOptionsBuilder<CommpDbContext>()
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", CommpDbContext.Schema))
            .Options;

        await using var db = new CommpDbContext(options);
        var productId = product.Value.ProductId;

        var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).ToList();
        LogApplying(logger, productId, pending.Count);
        await db.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);

        await ClaimAsync(db, productId, cancellationToken).ConfigureAwait(false);
        await GrantRuntimeRoleAsync(db, database.Value.RuntimeRole, cancellationToken).ConfigureAwait(false);
        LogDone(logger, productId);
    }

    private async Task ClaimAsync(CommpDbContext db, string productId, CancellationToken cancellationToken)
    {
        var claimed = await db.ProductInstances.Select(x => x.ProductId).ToListAsync(cancellationToken).ConfigureAwait(false);
        if (claimed.Count == 0)
        {
            db.ProductInstances.Add(ProductInstance.Claim(productId, clock.GetUtcNow()));
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return;
        }

        if (claimed.Count != 1 || claimed[0] != productId)
        {
            throw new InvalidOperationException(
                $"This database belongs to {string.Join(", ", claimed)}, not {productId}. Check the connection strings.");
        }
    }

    private static async Task GrantRuntimeRoleAsync(CommpDbContext db, string role, CancellationToken cancellationToken)
    {
        // The role name is validated by DatabaseOptions ([a-z_][a-z0-9_]*) and quoted as an identifier.
        var r = $"\"{role}\"";
        var s = $"\"{CommpDbContext.Schema}\"";
#pragma warning disable EF1002 // identifiers cannot be parameters; both are validated constants
        await db.Database.ExecuteSqlRawAsync(
            $"""
            GRANT USAGE ON SCHEMA {s} TO {r};
            GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA {s} TO {r};
            GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA {s} TO {r};
            ALTER DEFAULT PRIVILEGES IN SCHEMA {s} GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO {r};
            ALTER DEFAULT PRIVILEGES IN SCHEMA {s} GRANT USAGE, SELECT ON SEQUENCES TO {r};
            REVOKE ALL ON TABLE {s}."__ef_migrations_history" FROM {r};
            """,
            cancellationToken).ConfigureAwait(false);
#pragma warning restore EF1002
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Migrating {ProductId}: {PendingCount} pending migration(s)")]
    private static partial void LogApplying(ILogger logger, string productId, int pendingCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Database ready for {ProductId}")]
    private static partial void LogDone(ILogger logger, string productId);
}
