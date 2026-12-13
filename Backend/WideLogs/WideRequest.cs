using Microsoft.Extensions.Logging;

namespace WideLogs;

public class WideRequest
{
    internal LogLevel Level { get; private set; } = LogLevel.Trace;

    private readonly Dictionary<string, object?> _fields = [];

    private readonly List<Event> _events = [];

    public string? Scope { get; set; }

    public Exception? Exception { get; private set; }

    public ILogger ToLogger() => new WideILogger(this);

    public WideRequest Set(string key, object? value)
    {
        _fields.Add(key, SanitizeForLog(value));
        return this;
    }

    private static object? SanitizeForLog(object? value)
    {
        if (value is string text)
        {
            return text.Replace("\r", string.Empty).Replace("\n", string.Empty);
        }

        return value;
    }

    public WideRequest LogCritical(string message, params object?[] values) => Log(LogLevel.Critical, message, values);

    public WideRequest LogError(string message, params object?[] values) => Log(LogLevel.Error, message, values);

    public WideRequest LogInfo(string message, params object?[] values) => Log(LogLevel.Information, message, values);

    public WideRequest LogWarning(string message, params object?[] values) => Log(LogLevel.Warning, message, values);

    public WideRequest LogDebug(string message, params object?[] values) => Log(LogLevel.Debug, message, values);

    public WideRequest LogTrace(string message, params object?[] values) => Log(LogLevel.Trace, message, values);

    public WideRequest Log(LogLevel level, string message, object?[] values)
    {
        if (Level < level)
        {
            Level = level;
        }

        _events.Add(new(DateTime.Now, level, message, Values: values));
        return this;
    }

    public IEnumerable<Event> Events(LogLevel minimum = LogLevel.Trace, LogLevel maximum = LogLevel.Critical)
    {
        return _events.Where(x => x.Level >= minimum && x.Level <= maximum);
    }

    public IReadOnlyDictionary<string, object?> Fields() => _fields;

    public WideRequest Set(LogLevel level)
    {
        Level = level;
        return this;
    }

    public WideRequest Set(Exception ex)
    {
        if (Exception is null)
        {
            Exception = ex;
        }
        else if (Exception is AggregateException aggregate)
        {
            Exception = new AggregateException(aggregate.InnerExceptions.Append(ex).ToArray());
        }
        else
        {
            Exception = new AggregateException(Exception, ex);
        }

        return this;
    }

    public void WriteTo(ILogger logger)
    {
        const string message = "{Fields} - {Message}";
        if (Exception is null)
        {
            logger.Log(Level, message, Fields(), Events());
        }
        else
        {
            logger.Log(Level, Exception, message, Fields(), Events());
        }
    }

    public record Event(DateTime Time, LogLevel Level, string Message, object?[] Values);
}
