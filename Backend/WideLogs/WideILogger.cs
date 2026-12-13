using Microsoft.Extensions.Logging;

namespace WideLogs;

public class WideILogger(WideRequest request) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        throw new NotImplementedException();
    }

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (exception is not null)
        {
            request.Set(exception);
        }

        if (state is object asObject)
        {
            request.Log(logLevel, "{State}", [asObject]);
        }
        else
        {
            request.Log(logLevel, "{State}", [formatter(state, exception)]);
        }
    }
}
