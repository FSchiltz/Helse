using System.Collections;
using Microsoft.Extensions.Logging;

namespace WideLogs;

public class WideRequest
{
    public LogLevel Level { get; private set; } = LogLevel.Trace;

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
        if (value is null)
        {
            return null;
        }

        if (value is string text)
        {
            return text.Replace("\r", string.Empty).Replace("\n", string.Empty);
        }

        if (value is IDictionary dictionary)
        {
            var sanitized = new Dictionary<object, object?>();
            foreach (DictionaryEntry entry in dictionary)
            {
                sanitized[entry.Key] = SanitizeForLog(entry.Value);
            }

            return sanitized;
        }

        if (value is IEnumerable enumerable && value is not string)
        {
            return enumerable.Cast<object?>()
                .Select(SanitizeForLog)
                .ToArray();
        }

        if (value.GetType().IsPrimitive || value is decimal || value is DateTime || value is Guid)
        {
            return value;
        }

        return value.ToString()?.Replace("\r", string.Empty).Replace("\n", string.Empty);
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

        var sanitizedValues = values.Select(SanitizeForLog).ToArray();
        _events.Add(new(DateTime.Now, level, message, Values: sanitizedValues));
        return this;
    }

    public IEnumerable<Event> Events(LogLevel minimum = LogLevel.Trace, LogLevel maximum = LogLevel.Critical)
    {
        return _events.Where(x => x.Level >= minimum && x.Level <= maximum);
    }

    public IReadOnlyDictionary<string, object?> Fields => _fields;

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
        var events = Events()
            .Select(l => new FormattedEvent(l.Time, l.Level, FormatMessage(l)))
            .ToArray();
        var sanitizedFields = SanitizeFieldsForLog(Fields);

        if (Exception is null)
        {
            logger.Log(Level, message, sanitizedFields, events);
        }
        else
        {
            logger.Log(Level, Exception, message, sanitizedFields, events);
        }
    }

    private static IReadOnlyDictionary<string, object?> SanitizeFieldsForLog(IReadOnlyDictionary<string, object?> fields)
    {
        var sanitized = new Dictionary<string, object?>(fields.Count);
        foreach (var pair in fields)
        {
            var sanitizedKey = pair.Key
                .Replace("\r", string.Empty)
                .Replace("\n", string.Empty);
            sanitized[sanitizedKey] = SanitizeForLog(pair.Value);
        }

        return sanitized;
    }

    private static string FormatMessage(Event logEvent)
    {
        var formatterLogger = new MessageFormatterLogger();
        formatterLogger.Log(logEvent.Level, logEvent.Message, logEvent.Values);
        return formatterLogger.Message
            ?? throw new InvalidOperationException("The event message could not be formatted.");
    }

    private sealed class MessageFormatterLogger : ILogger
    {
        public string? Message { get; private set; }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Message = formatter(state, exception);
        }
    }

    public record Event(DateTime Time, LogLevel Level, string Message, object?[] Values);

    public record FormattedEvent(DateTime Time, LogLevel Level, string Message);
}
