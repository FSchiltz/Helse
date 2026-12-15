using Helse.Api.Data;
using LinqToDB;
using LinqToDB.Data;
using WideLogs;

namespace Tests.Unit.Data;

public class ContextLoggingTests
{
    [Fact]
    public void CommonContext_RecordsContextInWideRequest()
    {
        using var db = new DataConnection(new DataOptions().UseSQLite("Data Source=:memory:"));
        var request = new WideRequest();

        _ = new CommonContext(db, request);

        var logEvent = Assert.Single(request.Events());
        Assert.Equal("Using database context {Context}", logEvent.Message);
        Assert.Equal(nameof(CommonContext), Assert.Single(logEvent.Values));
    }
}
