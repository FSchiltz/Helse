using Helse.Api.Data.Models.Common;
using Helse.Api.Data.Models.Health;
using Helse.Api.Data.Models.Persons;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Configurations;
using LinqToDB;
using LinqToDB.Data;
using Testcontainers.PostgreSql;
using LinqToDB.Mapping;
using Helse.Api.Configuration;
using Helse.Api.Data.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WideLogs;

namespace Tests;

public class PostgresFixture : IAsyncLifetime, IDatabaseFixture
{
    IContainer? container;

    private int Port { get; set; }

    private string? ConnectionString { get; set; }

    public async ValueTask DisposeAsync()
    {
        if (container is not null)
        {
            await container.StopAsync();
        }
    }

    public async ValueTask InitializeAsync()
    {
        TestcontainersSettings.ResourceReaperEnabled = false;

        // Create a new instance of a container.
        container = new PostgreSqlBuilder("postgres:15.1")
          .WithPortBinding(5432, true)
          .WithEnvironment("POSTGRES_USER", "postgres")
          .WithEnvironment("POSTGRES_PASSWORD", "postgres")
          .WithEnvironment("POSTGRES_DB", "helse")
          .Build();

        // Start the container.
        await container.StartAsync();

        Port = container.GetMappedPublicPort(5432);
    }

    public async Task<DataConnection> GetDb()
    {
        var temp = await GetTempDB();
        var mapper = new MappingSchema();
        mapper.SetConverter<DateTime, DateTime>(x => DateTime.SpecifyKind(x, DateTimeKind.Utc));

        var db = new DataConnection(new DataOptions().UsePostgreSQL(temp).UseMappingSchema(mapper));

        ConnectionString = temp;
        return db;
    }

    private string GetDatabaseConnection(string? name)
    {
        return $"Server={container?.Hostname};Port={Port};{(name is null ? "" : $"Database={name};")}User Id=postgres;Password=postgres; Include Error Detail=true";
    }

    private static readonly Random random = new();

    private static string RandomString(int length)
    {
        const string chars = "abcdefghijklmnopqrstuvwxyz";
        return new string([.. Enumerable.Repeat(chars, length).Select(s => s[random.Next(s.Length)])]);
    }

    private async Task<string> GetTempDB()
    {
        string name = RandomString(10);
        await using var _db = new DataConnection(new DataOptions().UsePostgreSQL(GetDatabaseConnection(null)));
        var result = await _db.ExecuteAsync($"CREATE DATABASE {name};");

        return GetDatabaseConnection(name);
    }

    public void Configure(DatabaseConfig config)
    {
        config.Postgres = ConnectionString ?? throw new InvalidOperationException("Db not initialized");
        config.Sqlite = "";
    }
}
