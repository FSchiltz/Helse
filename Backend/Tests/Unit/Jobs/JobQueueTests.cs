using Helse.Api.Jobs;
using Helse.Api.Logic.Import;

namespace Tests.Unit.Jobs;

public class JobQueueTests
{
    [Fact]
    public void StartAndStop_UpdateJobStatus()
    {
        var queue = new JobQueue();
        var jobId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        queue.Enqueue(jobId, "Import", CreateTask(taskId));

        queue.Start(taskId);
        Assert.Equal(JobStatus.InProgress, queue.GetResult(jobId).Status);

        queue.Stop(taskId);
        Assert.Equal(JobStatus.Done, queue.GetResult(jobId).Status);
        Assert.Equal(JobStatus.Done, queue.GetResult(jobId).Tasks[taskId].Status);
    }

    [Fact]
    public void JobRemainsInProgressUntilAllTasksFinish()
    {
        var queue = new JobQueue();
        var jobId = Guid.NewGuid();
        var firstTaskId = Guid.NewGuid();
        var secondTaskId = Guid.NewGuid();
        queue.Enqueue(jobId, "Import", CreateTask(firstTaskId));
        queue.Enqueue(jobId, "Import", CreateTask(secondTaskId));

        queue.Start(firstTaskId);
        queue.Stop(firstTaskId);

        Assert.Equal(JobStatus.InProgress, queue.GetResult(jobId).Status);

        queue.Start(secondTaskId);
        queue.Stop(secondTaskId);

        Assert.Equal(JobStatus.Done, queue.GetResult(jobId).Status);
    }

    [Fact]
    public void EnqueueAfterCompletionReopensJobStatus()
    {
        var queue = new JobQueue();
        var jobId = Guid.NewGuid();
        var firstTaskId = Guid.NewGuid();
        var secondTaskId = Guid.NewGuid();
        queue.Enqueue(jobId, "Import", CreateTask(firstTaskId));
        queue.Start(firstTaskId);
        queue.Stop(firstTaskId);

        queue.Enqueue(jobId, "Import", CreateTask(secondTaskId));

        Assert.Equal(JobStatus.NotStarted, queue.GetResult(jobId).Status);
        Assert.Equal(JobStatus.NotStarted, queue.GetResult(jobId).Tasks[secondTaskId].Status);
    }

    private static BackgroundTask CreateTask(Guid id) =>
        new(id, 1, "Import", (_, _, _, _) => Task.FromResult("done"));
}
