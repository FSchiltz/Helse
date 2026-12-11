using Helse.Api.Logic.Import;

namespace Helse.Api.Jobs;

internal record JobResultInfo(Guid Id, JobResult Result);

internal class TaskResult
{
    public Guid Id { get; set; }

    public double Progress { get; set; }

    /// <summary>
    /// Task result
    /// </summary>
    public string? Result { get; set; }

    public string? Error { get; set; }

    public required DateTime Start { get; set; }

    public DateTime? Stop { get; set; }

    public JobStatus Status { get; set; }

    public required string Description { get; set; }
}

internal class JobResult
{
    public required string Description { get; set; }
    
    public required long UserId { get; set; }

    public JobStatus Status { get; set; }

    public required DateTime Enque { get; set; }

    public required Dictionary<Guid, TaskResult> Tasks { get; set; } = [];
}
