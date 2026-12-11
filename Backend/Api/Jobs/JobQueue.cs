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
        _queue.Writer.TryWrite(value);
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

        var result = new TaskResult()
        {
            Progress = 0,
            Status = JobStatus.NotStarted,
            Start = DateTime.MinValue,
            Description = value.Description,
        };
        job.Tasks.Add(value.Id, result);
        _results.Add(value.Id, result);
    }

    public void Progress(Guid id, double progress)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(progress, 100);
        _results[id].Progress = progress;
    }

    public void Start(Guid id)
    {
        // todo check if the job sttaus needs to change
        _results[id].Status = JobStatus.InProgress;
        _results[id].Progress = 0;
        _results[id].Start = DateTime.Now;
    }

    public void Stop(Guid id)
    {
        // todo check if the job sttaus needs to change
        _results[id].Status = JobStatus.Done;
        _results[id].Progress = 100;
        _results[id].Stop = DateTime.Now;
    }

    public void Error(Guid id, Exception error)
    {
        // todo check if the job sttaus needs to change
        _results[id].Status = JobStatus.InError;
        _results[id].Error = error.Message;
        _results[id].Stop = DateTime.Now;
    }

    public JobResult GetResult(Guid id) => _jobs[id];

    public JobResultInfo[] GetJobs() => [.. _jobs.Select(x => new JobResultInfo(x.Key, x.Value))];

    public void Cancel(Guid id)
    {
        // todo check if the job sttaus needs to change
        _results[id].Status = JobStatus.Cancel;
        _results[id].Stop = DateTime.Now;
    }

    public void Status(Guid id, string status)
    {
        // todo check if the job sttaus needs to change
        _results[id].Result = status;
    }
}
