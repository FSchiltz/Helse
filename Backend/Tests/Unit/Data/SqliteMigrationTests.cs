using Helse.Api.Configuration;
using Helse.Api.Data;
using Helse.Api.Data.Helpers;
using Helse.Api.Data.Models.Health;
using Helse.Api.Data.Models.Persons;
using Helse.Api.Data.Services;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using LinqToDB.Mapping;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WideLogs;

namespace Tests.Unit.Data;

public class SqliteMigrationTests
{
    [Fact]
    public void PostgresConfigurationTakesPrecedenceOverDefaultSqlite()
    {
        var config = new DatabaseConfig
        {
            Postgres = "Host=postgres",
            Sqlite = "Data Source=helse.db",
        };

        var settings = config;

        Assert.Equal(DatabaseProvider.Postgres, settings.DatabaseType);
        Assert.Equal("Host=postgres", settings.Postgres);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void EmptySqliteConfigurationUsesSystemDatabaseLocation(string sqlite)
    {
        var settings = new DatabaseConfig { Sqlite = sqlite };
        var connectionString = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(
           settings.Sqlite.GetSqliteConnectionString());

        Assert.Equal(DatabaseProvider.Sqlite, settings.DatabaseType);
        Assert.True(Path.IsPathFullyQualified(connectionString.DataSource));
        Assert.Equal("helse.db", Path.GetFileName(connectionString.DataSource));
        Assert.True(connectionString.ForeignKeys);
        Assert.True(Directory.Exists(Path.GetDirectoryName(connectionString.DataSource)));
    }

    [Fact]
    public async Task SqliteMigrationsCreateSchemaAndSupportSummaryQueries()
    {
        var path = Path.Combine(Path.GetTempPath(), $"helse-{Guid.NewGuid():N}.sqlite");
        var connectionString = $"Data Source={path};Foreign Keys=True";
        var config = new DatabaseConfig { Sqlite = connectionString };

        try
        {
            var settings = config;
            Assert.Equal(DatabaseProvider.Sqlite, settings.DatabaseType);

            var migration = new MigrationService(Options.Create(config), NullLogger<MigrationService>.Instance, Options.Create(new WideLogsSettings()));
            await migration.StartAsync(TestContext.Current.CancellationToken);

            var mapper = new MappingSchema();
            mapper.SetConverter<DateTime, DateTime>(x => DateTime.SpecifyKind(x, DateTimeKind.Utc));

            await using var db = new DataConnection(
                new DataOptions()
                    .UseSQLite(connectionString)
                    .UseMappingSchema(mapper.GetSqliteMappingSchema()));

            Assert.Equal(19, await db.GetTable<MetricType>().CountAsync(TestContext.Current.CancellationToken));
            Assert.Equal(6, await db.GetTable<MetricGroup>().CountAsync(TestContext.Current.CancellationToken));
            Assert.Empty(await db.GetTable<Helse.Api.Data.Models.Persons.Settings>().ToArrayAsync(TestContext.Current.CancellationToken));
            Assert.Empty(await db.GetTable<Helse.Api.Data.Models.Admin.Settings>().ToArrayAsync(TestContext.Current.CancellationToken));

            var personId = await db.GetTable<Person>().InsertWithInt64IdentityAsync(() => new Person
            {
                Identifier = "sqlite-test-person",
                Name = "SQLite",
                Created = DateTime.UtcNow,
            }, token: TestContext.Current.CancellationToken);
            var userId = await db.GetTable<User>().InsertWithInt64IdentityAsync(() => new User
            {
                Identifier = "sqlite-test-user",
                Password = "test",
                PersonId = personId,
                Type = 1,
                Created = DateTime.UtcNow,
            }, token: TestContext.Current.CancellationToken);
            await db.GetTable<Address>().InsertAsync(() => new Address
            {
                Id = 1,
                Person = personId,
            }, token: TestContext.Current.CancellationToken);
            await db.GetTable<Metric>().InsertAsync(() => new Metric
            {
                PersonId = personId,
                UserId = userId,
                Type = 1,
                Date = DateTime.UtcNow,
                Value = "50",
                SourceId = "sqlite-test-source",
                Created = DateTime.UtcNow,
            }, token: TestContext.Current.CancellationToken);

            var context = new MetricRepo(db, new WideRequest());
            var result = await context.GetSummaryMetrics(
                1,
                personId,
                1,
                Helse.Models.Metrics.MetricSummary.Mean,
                DateTime.UtcNow.AddDays(-1),
                DateTime.UtcNow.AddDays(1));

            Assert.Single(result);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
