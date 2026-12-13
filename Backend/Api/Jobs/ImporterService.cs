using System.Diagnostics;
using Helse.Models.Imports;

namespace Helse.Api.Jobs;

internal record BackgroundTask(Guid Id, long UserId, string Description, Func<IServiceScope, long, Action<double>, CancellationToken, Task<string>> Action);

internal class ImporterService(IServiceProvider serviceProvider, IJobQueue queue, ILogger<ImporterService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var job = await queue.DequeueAsync(stoppingToken);
            var stopwatch = Stopwatch.StartNew();
            try
            {
                using var scope = serviceProvider.CreateScope();
                queue.Start(job.Id);
                var result = await job.Action(scope, job.UserId, (x) => queue.Progress(job.Id, x), stoppingToken);
                queue.Status(job.Id, result);
                queue.Stop(job.Id);
                logger.LogInformation("Import job {JobId} completed in {ElapsedMs}ms", job.Id, stopwatch.ElapsedMilliseconds);

            }
            catch (OperationCanceledException)
            {
                queue.Cancel(job.Id);
                logger.LogInformation("Import job {JobId} was cancelled", job.Id);
                break;
            }
            catch (Exception ex)
            {
                queue.Error(job.Id, ex);
                logger.LogError(ex, "Import job {JobId} failed", job.Id);
            }
        }
    }

    internal record JobInput(ImportTypes Type, Stream? File, ImportData? Data, long Person, string Kind)
    {
        public Stream FromFile => File ?? throw new InvalidDataException();

        public ImportData FromData => Data ?? throw new InvalidDataException();
    }
}
