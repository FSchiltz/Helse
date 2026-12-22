using Helse.Api.Configuration;
using Helse.Api.Data.Services;
using LinqToDB;
using LinqToDB.Data;
using LinqToDB.Mapping;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WideLogs;

namespace Tests.Unit.Data;

public abstract class ContextTests(DatabaseFixture fixture)
{
    private protected readonly WideRequest _interceptor = new();

    protected async Task<DataConnection> GetDb()
    {
        var temp = await fixture.GetTempDB();
        var mapper = new MappingSchema(); mapper.SetConverter<DateTime, DateTime>(x => DateTime.SpecifyKind(x, DateTimeKind.Utc));

        var db = new DataConnection(new DataOptions().UsePostgreSQL(temp).UseMappingSchema(mapper));

        await DatabaseFixture.InitForUnit(db);
        return db;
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
