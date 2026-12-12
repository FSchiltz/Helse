namespace Helse.Api.Jobs;

internal interface IJobQueue
{
    void Enqueue(Guid jobId, string description, BackgroundTask value);

    ValueTask<BackgroundTask> DequeueAsync(CancellationToken token);

    void Start(Guid id);

    void Stop(Guid id);

    void Progress(Guid id, double progress);

    JobResult GetResult(Guid id);

    JobResultInfo[] GetJobs();

    void Cancel(Guid id);

    void Error(Guid id, Exception ex);

    void Status(Guid id, string status);
}
