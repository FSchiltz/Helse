using Helse.Api.Configuration;
using Helse.Api.Data.Helpers;
using LinqToDB;
using LinqToDB.Data;
using LinqToDB.Mapping;
using Microsoft.Data.Sqlite;

namespace Tests;

public class SqlLiteFixture : IAsyncLifetime, IDatabaseFixture
{
    private string? connection;

    public bool SupportSchema => false;

    public void Configure(DatabaseConfig config)
    {
        config.Sqlite = connection ?? throw new InvalidOperationException("Database not initialized");
    }

    public ValueTask DisposeAsync()
    {
        return ValueTask.CompletedTask;
    }

    public Task<DataConnection> GetDb()
    {
        var databaseDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        connection = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(databaseDirectory, $"{Guid.NewGuid()}.db"),
            ForeignKeys = true,
        }.ToString();

        var mapper = new MappingSchema();
        mapper.SetConverter<DateTime, DateTime>(x => DateTime.SpecifyKind(x, DateTimeKind.Utc));

        var db = new DataConnection(new DataOptions().UseSQLite(connection)
                    .UseMappingSchema(mapper.GetSqliteMappingSchema()));
        return Task.FromResult(db);
    }

    public ValueTask InitializeAsync()
    {
        return ValueTask.CompletedTask;
    }
}
