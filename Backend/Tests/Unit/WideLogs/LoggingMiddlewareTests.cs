using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WideLogs;

namespace Tests.Unit.WideLogs;

public class LoggingMiddlewareTests
{
    [Fact]
    public async Task Log_EmitsAllEventsInOneEntryAtTheHighestEventLevel()
    {
        var logger = new CapturingLogger();
        var services = new ServiceCollection()
            .AddSingleton(Options.Create(new WideLogsSettings()))
            .AddScoped<WideRequest>()
            .AddSingleton<ILoggerFactory>(new CapturingLoggerFactory(logger))
            .BuildServiceProvider();
        using var serviceScope = services.CreateScope();
        var context = new DefaultHttpContext
        {
            RequestServices = serviceScope.ServiceProvider
        };

        var middleware = LoggingMiddleware.Log(_ =>
        {
            var request = context.RequestServices.GetRequiredService<WideRequest>();
            request.Scope = "TestScope";
            request.Set("RequestId", 42)
                .LogInfo("Ignored event")
                .LogWarning("Handled event {{Count}}: {Count:D2}", 3);
            return Task.CompletedTask;
        });

        await middleware(context);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("Ignored event", entry.Message);
        Assert.Contains("Handled event {Count}: 03", entry.Message);
    }

    [Fact]
    public async Task Log_InvokesNextWhenScopeIsNotSet()
    {
        var logger = new CapturingLogger();
        var services = new ServiceCollection()
            .AddSingleton(Options.Create(new WideLogsSettings()))
            .AddScoped<WideRequest>()
            .AddSingleton<ILoggerFactory>(new CapturingLoggerFactory(logger))
            .BuildServiceProvider();
        using var serviceScope = services.CreateScope();
        var context = new DefaultHttpContext
        {
            RequestServices = serviceScope.ServiceProvider
        };
        var nextInvoked = false;
        var middleware = LoggingMiddleware.Log(_ =>
        {
            nextInvoked = true;
            return Task.CompletedTask;
        });

        await middleware(context);

        Assert.True(nextInvoked);
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public async Task Log_LogsUnhandledExceptionAtErrorLevelAndRethrowsIt()
    {
        var logger = new CapturingLogger();
        var services = new ServiceCollection()
            .AddSingleton(Options.Create(new WideLogsSettings()))
            .AddScoped<WideRequest>()
            .AddSingleton<ILoggerFactory>(new CapturingLoggerFactory(logger))
            .BuildServiceProvider();
        using var serviceScope = services.CreateScope();
        var context = new DefaultHttpContext
        {
            RequestServices = serviceScope.ServiceProvider
        };
        var exception = new InvalidOperationException("Request failed");
        var middleware = LoggingMiddleware.Log(_ => throw exception);

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => middleware(context));

        Assert.Same(exception, thrown);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Same(exception, entry.Exception);
        Assert.Contains("Unhandled exception processing", entry.Message);
    }

    private sealed class CapturingLoggerFactory(CapturingLogger logger) : ILoggerFactory
    {
        public ILogger CreateLogger(string categoryName) => logger;

        public void AddProvider(ILoggerProvider provider)
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class CapturingLogger : ILogger
    {
        private IEnumerable<KeyValuePair<string, object?>>? _scope;

        public List<LogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            _scope = state as IEnumerable<KeyValuePair<string, object?>>;
            return NoopDisposable.Instance;
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new(
                logLevel,
                formatter(state, exception),
                _scope?.ToArray() ?? [],
                exception));
        }
    }

    private sealed record LogEntry(
        LogLevel Level,
        string Message,
        KeyValuePair<string, object?>[] Scope,
        Exception? Exception);

    private sealed class NoopDisposable : IDisposable
    {
        public static NoopDisposable Instance { get; } = new();

        public void Dispose()
        {
        }
    }
}
