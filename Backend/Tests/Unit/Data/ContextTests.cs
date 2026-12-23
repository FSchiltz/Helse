using Helse.Api.Configuration;
using Helse.Api.Data.Models.Common;
using Helse.Api.Data.Models.Health;
using Helse.Api.Data.Models.Persons;
using Helse.Api.Data.Services;
using LinqToDB;
using LinqToDB.Data;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WideLogs;

namespace Tests.Unit.Data;

public abstract class ContextTests(IDatabaseFixture fixture)
{
    private protected readonly WideRequest _interceptor = new();

    protected async Task<DataConnection> GetDb()
    {
        var db = await fixture.GetDb();
        await InitForUnit(db);
        return db;
    }

    private async Task InitForUnit(DataConnection db)
    {
        if (fixture.SupportSchema)
        {
            await db.ExecuteAsync("CREATE SCHEMA health;");
            await db.ExecuteAsync("CREATE SCHEMA person;");
            await db.ExecuteAsync("CREATE SCHEMA common;");
            await db.ExecuteAsync("CREATE SCHEMA admin;");
        }
        await db.CreateTableAsync<Event>();
        await db.CreateTableAsync<EventType>();
        await db.CreateTableAsync<Metric>();
        await db.CreateTableAsync<MetricType>();
        await db.CreateTableAsync<Person>();
        await db.CreateTableAsync<User>();
        await db.CreateTableAsync<Units>();
        await db.CreateTableAsync<MetricGroup>();
        await db.CreateTableAsync<Right>();
        await db.CreateTableAsync<Settings>();
        await db.CreateTableAsync<Helse.Api.Data.Models.Admin.Settings>();
    }

    /// <summary>
    /// This should be better but it does not works
    /// </summary>
    /// <param name="db"></param>
    /// <returns></returns>
    private static async Task InitForUnit(string db)
    {
        var config = new DatabaseConfig { Postgres = db };
        var migration = new MigrationService(Options.Create(config), NullLogger<MigrationService>.Instance, Options.Create(new WideLogsSettings()));
        await migration.StartAsync(TestContext.Current.CancellationToken);
    }
}
