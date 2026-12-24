using LinqToDB.Data;
using Helse.Api.Configuration;

namespace Tests;

[CollectionDefinition("Postgres")]
public class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    // This class has no code, and is never created. Its purpose is simply
    // to be the place to apply [CollectionDefinition] and all the
    // ICollectionFixture<> interfaces.
}

[CollectionDefinition("SqlLite")]
public class SqlLiteCollection : ICollectionFixture<SqlLiteFixture>
{
    // This class has no code, and is never created. Its purpose is simply
    // to be the place to apply [CollectionDefinition] and all the
    // ICollectionFixture<> interfaces.
}

public interface IDatabaseFixture
{
    bool SupportSchema { get; }

    void Configure(DatabaseConfig config);
    ValueTask DisposeAsync();
    Task<DataConnection> GetDb();
    ValueTask InitializeAsync();
}
