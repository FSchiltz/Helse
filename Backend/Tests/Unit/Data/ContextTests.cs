using LinqToDB;
using LinqToDB.Data;
using LinqToDB.Mapping;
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
}
