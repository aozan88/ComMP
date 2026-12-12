using ComMP.Application.Platform;
using ComMP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace ComMP.Infrastructure.Platform;

internal sealed partial class ProductDatabaseProbe(
    CommpDbContext db,
    IOptions<ProductOptions> product,
    ILogger<ProductDatabaseProbe> logger) : IProductDatabaseProbe
{
    private const string UndefinedTable = "42P01";
    private const string InvalidSchemaName = "3F000";
    private const string InsufficientPrivilege = "42501";

    public async Task<ProductDatabaseState> CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            var claimed = await db.ProductInstances.AsNoTracking()
                .Select(x => x.ProductId)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (claimed.Count == 0)
            {
                return ProductDatabaseState.NotMigrated;
            }

            if (claimed.Count != 1 || claimed[0] != product.Value.ProductId)
            {
                LogMismatch(logger, product.Value.ProductId);
                return ProductDatabaseState.ProductMismatch;
            }

            return ProductDatabaseState.Healthy;
        }
        catch (PostgresException ex) when (ex.SqlState is UndefinedTable or InvalidSchemaName or InsufficientPrivilege)
        {
            return ProductDatabaseState.NotMigrated;
        }
        catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException or ArgumentException or TimeoutException)
        {
            LogUnreachable(logger, ex.GetType().Name);
            return ProductDatabaseState.Unreachable;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Database belongs to another product than {ProductId}")]
    private static partial void LogMismatch(ILogger logger, string productId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database unreachable ({ExceptionType})")]
    private static partial void LogUnreachable(ILogger logger, string exceptionType);
}
