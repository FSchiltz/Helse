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

    [Fact]
    public void ContextMethod_RecordsContextAndMethodInWideRequest()
    {
        using var db = new DataConnection(new DataOptions().UseSQLite("Data Source=:memory:"));
        var request = new WideRequest();
        var context = new TestContext(db, request);

        context.Run();

        var logEvent = request.Events().Last();
        Assert.Equal("Executing database context method {Context}.{Method}", logEvent.Message);
        Assert.Equal(nameof(TestContext), logEvent.Values[0]);
        Assert.Equal(nameof(TestContext.Run), logEvent.Values[1]);
    }

    private sealed class TestContext(DataConnection db, WideRequest request) : BaseContext(db, request)
    {
        public void Run() => LogCall();
    }
}
