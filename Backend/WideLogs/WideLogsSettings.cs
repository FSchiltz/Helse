using Microsoft.Extensions.Logging;

namespace WideLogs;

public class WideLogsSettings
{
    public const string Section = "WideLogs";

    /// <summary>
    /// Define the minimum level of events that appear in a wide logs
    /// </summary>
    public LogLevel MinimumEventsLevel { get; internal set; } = LogLevel.Debug;
}