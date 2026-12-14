using Helse.Models.Events;
using Helse.Models.Metrics;

namespace Helse.Models.Imports;

public class ImportData
{
    public List<CreateMetric> Metrics { get; set; } = [];

    public List<CreateEvent> Events { get; set; } = [];

    public required ImportTypes Source { get; set; }
}

/// <summary>
/// Represent the information needed by the server to create a job.
/// If the Id is present it will link that task to an existing job.
/// </summary>
public sealed record JobInfo(string? Name, Guid? Id, string TaskName);
