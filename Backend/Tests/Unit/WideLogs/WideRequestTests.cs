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

        request.WriteTo(logger);

        var state = Assert.IsAssignableFrom<IEnumerable<KeyValuePair<string, object?>>>(logger.State);
        var eventValue = Assert.Single(state, property => property.Key == "Message").Value;
        var logEvent = Assert.Single(Assert.IsAssignableFrom<IEnumerable<WideRequest.Event>>(eventValue));

        Assert.Equal("Handled event {Count}: 03", logEvent.Message);
        Assert.Equal(3, Assert.Single(logEvent.Values));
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
