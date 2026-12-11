using System.ComponentModel;

namespace Helse.Models.Imports;

public record ImportType(int Type, string? Name);

/// <summary>
/// Represent the Id of a task and it's parent job
/// </summary>
/// <param name="Id">The Id of the subtask</param>
/// <param name="JobId">the Id of the running job</param>
public record TaskId(Guid Id, Guid JobId);

/// <summary>
/// Import file type supported by the app
/// </summary>
public enum ImportTypes
{
    /// <summary>
    /// Manually added data
    /// </summary>
    None = 0,

    [Description("Redmi watch fitness file")]
    RedmiWatch,

    [Description("Data from health connect on android")]
    GoogleHealthConnect,

    [Description("Data from the Clue application")]
    Clue,

    [Description("Data from an .abt file from the Baby Tracker application")]
    BabyTracker,

    [Description("List of metric and events directly")]
    Raw,
}
