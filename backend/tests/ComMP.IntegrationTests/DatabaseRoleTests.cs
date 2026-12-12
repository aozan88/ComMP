using Npgsql;

namespace ComMP.IntegrationTests;

/// <summary>Runtime and migration roles are separate (O-1, D-12): the API role has data privileges only.</summary>
public sealed class DatabaseRoleTests
{
    public static TheoryData<string> Products => new(TestProducts.Keys);

    [Theory]
    [MemberData(nameof(Products))]
    public async Task Runtime_role_can_read_its_data(string product)
    {
        await MigrateAsync(product);
        await using var conn = new NpgsqlConnection(TestProducts.Connection(product, "Default"));
        await conn.OpenAsync(TestContext.Current.CancellationToken);
        await using var cmd = new NpgsqlCommand("SELECT count(*) FROM commp.product_instance", conn);

        Assert.Equal(1L, await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [MemberData(nameof(Products))]
    public async Task Runtime_role_cannot_change_the_schema(string product)
    {
        await MigrateAsync(product);
        await using var conn = new NpgsqlConnection(TestProducts.Connection(product, "Default"));
        await conn.OpenAsync(TestContext.Current.CancellationToken);

        foreach (var ddl in new[] { "CREATE TABLE commp.should_fail (id int)", "DROP TABLE commp.product_instance", "CREATE DATABASE should_fail" })
        {
            await using var cmd = new NpgsqlCommand(ddl, conn);
            var ex = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, ex.SqlState);
        }
    }

    [Fact]
    public async Task Af_credentials_do_not_open_the_budox_instance()
    {
        var af = new NpgsqlConnectionStringBuilder(TestProducts.Connection("af", "Default"));
        var budox = new NpgsqlConnectionStringBuilder(TestProducts.Connection("budox", "Default"));
        Assert.NotEqual(af.Port, budox.Port);

        af.Port = budox.Port;
        af.Database = budox.Database;
        await using var conn = new NpgsqlConnection(af.ConnectionString);

        await Assert.ThrowsAsync<PostgresException>(() => conn.OpenAsync(TestContext.Current.CancellationToken));
    }

    private static async Task MigrateAsync(string product)
    {
        await using var factory = TestProducts.CreateFactory(product);
        await TestProducts.MigrateAsync(factory);
    }
}
