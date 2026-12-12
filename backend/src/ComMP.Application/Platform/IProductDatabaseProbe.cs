namespace ComMP.Application.Platform;

public enum ProductDatabaseState
{
    Healthy,
    Unreachable,
    NotMigrated,
    ProductMismatch,
}

/// <summary>Checks, with the runtime credentials, that the database belongs to this product.</summary>
public interface IProductDatabaseProbe
{
    Task<ProductDatabaseState> CheckAsync(CancellationToken cancellationToken);
}
