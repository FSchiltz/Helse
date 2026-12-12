using System.Threading.Channels;
using Helse.Api.Logic.Import;

namespace Helse.Api.Jobs;

internal sealed class JobQueue : IJobQueue
{
    private readonly Channel<BackgroundTask> _queue = Channel.CreateUnbounded<BackgroundTask>();

    private readonly Dictionary<Guid, TaskResult> _results = [];

    private readonly Dictionary<Guid, JobResult> _jobs = [];

    public ValueTask<BackgroundTask> DequeueAsync(CancellationToken token)
    {
        return _queue.Reader.ReadAsync(token);
    }

    public void Enqueue(Guid jobId, string description, BackgroundTask value)
    {
        if (!_jobs.TryGetValue(jobId, out var job))
        {
            job = new()
            {
                UserId = value.UserId,
                Enque = DateTime.UtcNow,
                Status = JobStatus.NotStarted,
                Tasks = [],
                Description = description,
            };
            _jobs.Add(jobId, job);
        }
        else if (job.Status is JobStatus.Done or JobStatus.InError or JobStatus.Cancel)
        {
            job.Status = JobStatus.NotStarted;
        }

        var result = new TaskResult()
        {
            Progress = 0,
            Status = JobStatus.NotStarted,
            Start = DateTime.MinValue,
            Description = value.Description,
        };
        job.Tasks.Add(value.Id, result);
        _results.Add(value.Id, result);

        if (!_queue.Writer.TryWrite(value))
        {
            throw new InvalidOperationException("The import queue is not accepting tasks.");
        }
    }

    public void Progress(Guid id, double progress)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(progress, 100);
        _results[id].Progress = progress;
    }

    public void Start(Guid id)
    {
        _results[id].Status = JobStatus.InProgress;
        _results[id].Progress = 0;
        _results[id].Start = DateTime.Now;
        GetJob(id).Status = JobStatus.InProgress;
    }

    public void Stop(Guid id)
    {
        _results[id].Status = JobStatus.Done;
        _results[id].Progress = 100;
        _results[id].Stop = DateTime.Now;
        UpdateJobStatus(GetJob(id));
    }

    public void Error(Guid id, Exception error)
    {
        _results[id].Status = JobStatus.InError;
        _results[id].Error = error.Message;
        _results[id].Stop = DateTime.Now;
        UpdateJobStatus(GetJob(id));
    }

    public JobResult GetResult(Guid id) => _jobs[id];

    public JobResultInfo[] GetJobs() => [.. _jobs.Select(x => new JobResultInfo(x.Key, x.Value))];

    public void Cancel(Guid id)
    {
        _results[id].Status = JobStatus.Cancel;
        _results[id].Stop = DateTime.Now;
        GetJob(id).Status = JobStatus.Cancel;
    }

    public void Status(Guid id, string status)
    {
        _results[id].Result = status;
    }

    private JobResult GetJob(Guid taskId) =>
        _jobs.Values.Single(job => job.Tasks.ContainsKey(taskId));

    private static void UpdateJobStatus(JobResult job)
    {
        var statuses = job.Tasks.Values.Select(task => task.Status).ToArray();

        if (statuses.Any(status => status == JobStatus.InProgress))
        {
            job.Status = JobStatus.InProgress;
        }
        else if (statuses.Any(status => status == JobStatus.NotStarted))
        {
            job.Status = JobStatus.InProgress;
        }
        else if (statuses.Any(status => status == JobStatus.InError))
        {
            job.Status = JobStatus.InError;
        }
        else if (statuses.Any(status => status == JobStatus.Cancel))
        {
            job.Status = JobStatus.Cancel;
        }
        else
        {
            job.Status = JobStatus.Done;
        }
    }
}
