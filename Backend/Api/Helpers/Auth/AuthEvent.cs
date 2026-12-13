namespace Helse.Api.Helpers.Auth;

internal sealed class AuthEvent(string name)
{
    private readonly Dictionary<string, object?> _fields = new(StringComparer.Ordinal);

    public string Name { get; } = name;

    public void Set(string name, object? value) => _fields[name] = value;

    public void Log(ILogger logger, string outcome, string traceId, Exception? exception = null)
    {
        var state = new List<KeyValuePair<string, object?>>
        {
            new("EventName", Name),
            new("Outcome", outcome),
            new("TraceId", traceId),
        };
        state.AddRange(_fields);
        state.Add(new("{OriginalFormat}", "Authentication event {EventName} ended with {Outcome}"));

        var level = exception is not null
            ? LogLevel.Error
            : outcome == "unauthorized"
                ? LogLevel.Warning
                : LogLevel.Information;

        logger.Log(
            level,
            new EventId(0, Name),
            state,
            exception,
            (_, _) => $"Authentication event {Name} ended with {outcome}");
    }
}
