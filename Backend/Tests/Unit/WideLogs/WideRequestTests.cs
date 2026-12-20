using Microsoft.Extensions.Logging;
using WideLogs;

namespace Tests.Unit.WideLogs;

public class WideRequestTests
{
    [Fact]
    public void WriteTo_FormatsEventMessageValuesLikeLogger()
    {
        var request = new WideRequest().LogInfo("Handled event {{Count}}: {Count:D2}", 3);
        var logger = new CapturingLogger();
        var settings = new WideLogsSettings();

        request.WriteTo(logger, settings);

        var state = Assert.IsType<IEnumerable<KeyValuePair<string, object?>>>(logger.State, exactMatch: false);
        var eventValue = Assert.Single(state, property => property.Key == "Message").Value;
        var logEvent = eventValue as dynamic[];
        Assert.NotNull(logEvent);
        Assert.NotEmpty(logEvent);

        var item = logEvent[0];
        Assert.NotNull(item);

        Assert.Equal("Handled event {{Count}}: {Count:D2}", Assert.Single(request.Events()).Message);
    }

    private sealed class CapturingLogger : ILogger
    {
        public object? State { get; private set; }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            State = state;
        }
    }
}
