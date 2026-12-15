using Helse.Api.Data;
using Helse.Api.Helpers;
using Helse.Models.Imports;
using Helse.Models.Persons;
using LinqToDB;
using Microsoft.AspNetCore.Mvc;
using Helse.Api.Jobs;
using System.Net;
using Helse.Api.Logic.Import;
using Helse.Api.Logic.Import.Clue;
using Helse.Api.Logic.Import.Redmi;
using Helse.Api.Logic.Import.Google;
using Helse.Api.Logic.Import.BabyTracker;
using WideLogs;

namespace Helse.Api.Logic;

/// <summary>
/// Logic for the import of file
/// </summary>
internal static class ImportLogic
{
    public static RouteGroupBuilder MapImports(this RouteGroupBuilder api)
    {
        /* Importer endpoint */
        var import = api.MapGroup("/import").RequireAuthorization();
        import.MapGet("/types", GetImportTypes)
            .Produces<List<ImportType>>((int)HttpStatusCode.OK)
            .Produces((int)HttpStatusCode.Unauthorized);

        import.MapPost("/{type}", PostFileAsync)
            .DisableAntiforgery()
            .Produces<TaskId>((int)HttpStatusCode.Accepted)
            .Produces((int)HttpStatusCode.Unauthorized);

        import.MapGet("/jobs/all", GetAllJobsAsync)
            .Produces<JobResultInfo[]>((int)HttpStatusCode.OK)
            .Produces((int)HttpStatusCode.Unauthorized);

        import.MapGet("/jobs", GetJobsAsync)
            .Produces<JobResultInfo[]>((int)HttpStatusCode.OK)
            .Produces((int)HttpStatusCode.Unauthorized);

        import.MapGet("/{id:Guid}", GetJobResultAsync)
            .Produces<JobResult>((int)HttpStatusCode.OK)
            .Produces((int)HttpStatusCode.NotFound)
            .Produces((int)HttpStatusCode.Unauthorized);

        import.MapPost("/list", PostListAsync)
            .Produces<TaskId>((int)HttpStatusCode.OK)
            .Produces((int)HttpStatusCode.Unauthorized);

        return api;
    }

    public static IResult GetImportTypes(WideRequest logger)
    {
        logger.Scope = "imports.types.list";
        var types = Enum.GetValues<ImportTypes>();
        logger.Set("Count", types.Length);
        return TypedResults.Ok(types.Select(x => new ImportType((int)x, x.DescriptionAttr())));
    }

    public static async Task<IResult> GetJobResultAsync([FromRoute] Guid id, IJobQueue queue, IUserContext users, HttpContext context, WideRequest logger)
    {
        logger.Scope = "imports.jobs.result";
        logger.Set("TaskId", id);
        var (error, user) = await users.GetUser(context.User, logger);
        if (error is not null)
        {
            return error;
        }

        var result = queue.GetResult(id);
        if (result.UserId != user.Id)
        {
            logger.Set("OwnedByUser", false);
            return TypedResults.NotFound();
        }

        logger.Set("OwnedByUser", true);
        return TypedResults.Ok(result);
    }

    public static async Task<IResult> GetJobsAsync(IJobQueue queue, IUserContext users, HttpContext context, WideRequest logger)
    {
        logger.Scope = "imports.jobs.list";
        var (error, user) = await users.GetUser(context.User, logger);
        if (error is not null)
        {
            return error;
        }

        var results = queue.GetJobs().Where(x => x.Result.UserId == user.Id).ToArray();
        logger.Set("JobCount", results.Length);

        return TypedResults.Ok(results);
    }

    public static async Task<IResult> GetAllJobsAsync(IJobQueue queue, IUserContext users, HttpContext context, WideRequest logger)
    {
        logger.Scope = "imports.jobs.list-all";
        var admin = await users.IsAdmin(context.User, logger);
        if (admin is not null)
        {
            return admin;
        }

        var results = queue.GetJobs();
        logger.Set("JobCount", results.Length);

        return TypedResults.Ok(results);
    }

    public static async Task<IResult> PostFileAsync([FromForm] IFormFile file, [FromRoute] int type, [FromQuery] long? patient, [AsParameters] JobInfo job, IUserContext users, IJobQueue queue, HttpContext context, WideRequest logger)
    {
        logger.Scope = "imports.file";
        logger.Set("ImportType", type).Set("PatientId", patient).Set("JobId", job.Id).Set("FileLength", file.Length);
        var (error, user) = await users.GetUser(context.User, logger);
        if (error is not null)
        {
            return error;
        }

        long person;
        if (patient is not null)
        {
            if (!await users.ValidateCaregiverAsync(user, patient.Value, RightType.Edit))
            {
                return TypedResults.Forbid();
            }
            person = patient.Value;
        }
        else
        {
            person = user.Id;
        }

        // generate a task id
        var id = Guid.NewGuid();
        if (job.Id is null)
        {
            job = job with { Id = Guid.NewGuid() };
        }

        // add the job in the queue  
        await using var stream = file.OpenReadStream();
        MemoryStream ms = new();
        // save the data so the background job does not fail
        await stream.CopyToAsync(ms);
        ms.Position = 0;
        var fileType = (ImportTypes)type;
        var description = $"Import from {fileType}{(patient is not null ? $" for {patient}" : string.Empty)}";

        var task = new BackgroundTask(id, user.Id, description,
                (scope, userId, progress, token) => Process(scope, userId, progress, new(fileType, ms, null, person, ""), token));
        queue.Enqueue(job.Id.Value, description, task);

        logger.Set("TaskId", id).Set("QueuedJobId", job.Id.Value).Set("TargetPersonId", person);
        logger.LogInfo("Queued {ImportType} file import {TaskId} as job {JobId}", fileType, id, job.Id.Value);

        // return the jobid
        return TypedResults.Created(default(string), new TaskId(id, job.Id.Value));
    }

    private static async Task<string> Process(IServiceScope scope, long userId, Action<double> progress, ImporterService.JobInput input, CancellationToken token)
    {
        var eventDb = scope.ServiceProvider.GetRequiredService<IEventContext>();
        var metricDb = scope.ServiceProvider.GetRequiredService<IMetricContext>();
        using Importer importer = input.Type switch
        {
            ImportTypes.Clue => new ClueImporter(input.FromFile, eventDb, metricDb, userId, input.Person),
            ImportTypes.RedmiWatch => new RedmiWatchImporter(input.FromFile, eventDb, metricDb, userId, input.Person),
            ImportTypes.GoogleHealthConnect => new GoogleImporter(input.FromFile, eventDb, metricDb, userId, input.Person),
            ImportTypes.BabyTracker => new BabyTrackerImporter(input.FromFile, eventDb, metricDb, userId, input.Person),
            ImportTypes.Raw => new ListImporter(input.FromData, eventDb, metricDb, userId, input.Person),
            _ => throw new NotSupportedException("Invalid file type"),
        };

        var results = await importer.Import(progress, token);
        var report = "";
        if (results.Metrics.Skipped != 0 || results.Metrics.Imported != 0)
        {
            report += $"{results.Metrics.Imported} ({results.Metrics.Skipped} skipped) {input.Kind} metrics.";
        }

        if (results.Events.Skipped != 0 || results.Events.Imported != 0)
        {
            report += $"{results.Events.Imported} ({results.Events.Skipped}  skipped){input.Kind} events.";
        }

        return report;
    }

    public static async Task<IResult> PostListAsync([FromBody] ImportData file, [FromQuery] long? patient, [AsParameters] JobInfo job, IUserContext users, IJobQueue queue, HttpContext context, WideRequest logger)
    {
        logger.Scope = "imports.list";
        logger.Set("PatientId", patient)
            .Set("JobId", job.Id)
            .Set("ImportType", file.Source)
            .Set("RecordCount", file.Metrics.Count + file.Events.Count);

        var (error, user) = await users.GetUser(context.User, logger);
        if (error is not null)
        {
            return error;
        }

        long person;
        if (patient is not null)
        {
            if (!await users.ValidateCaregiverAsync(user, patient.Value, RightType.Edit))
            {
                return TypedResults.Forbid();
            }
            person = patient.Value;
        }
        else
        {
            person = user.Id;
        }

        // generate a task id
        var id = Guid.NewGuid();
        if (job.Id is null)
        {
            job = job with { Id = Guid.NewGuid() };
        }

        var description = $"{job.Name ?? "Import raw"} {(patient is not null ? $" for {patient}" : string.Empty)}";
        var task = new BackgroundTask(id, user.Id, job.TaskName,
            (scope, userId, progress, token) => Process(scope, userId, progress, new(ImportTypes.Raw, null, file, person, job.TaskName), token));
        queue.Enqueue(job.Id.Value, description, task);
        logger.Set("TaskId", id).Set("QueuedJobId", job.Id.Value).Set("TargetPersonId", person);
        logger.LogInfo("Queued raw import {TaskId} as job {JobId}", id, job.Id.Value);

        // return the jobid
        return TypedResults.Created(default(string), new TaskId(id, job.Id.Value));
    }
}
