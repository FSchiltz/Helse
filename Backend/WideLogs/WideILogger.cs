using Microsoft.Extensions.Logging;

namespace WideLogs;

public class WideILogger(WideRequest request) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (exception is not null)
        {
            request.Set(exception);
        }

        request.Log(logLevel, "{State}", [formatter(state, exception)]);
    }
}
