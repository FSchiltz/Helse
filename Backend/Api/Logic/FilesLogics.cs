using System.Net;
using Helse.Api.Data;
using Helse.Api.Helpers;
using Helse.Models.Common;
using Helse.Models.Files;
using Helse.Models.Persons;
using Microsoft.AspNetCore.Mvc;
using WideLogs;

namespace Helse.Api.Logic;

internal static class FilesLogics
{
    public static RouteGroupBuilder MapFiles(this RouteGroupBuilder api)
    {
        var files = api.MapGroup("/files").RequireAuthorization();

        files.MapGet("/{id}", GetFileAsync)
        .Produces<Models.Files.File>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        files.MapGet("/data/{id}", GetDataAsync)
        .Produces<FileData>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        files.MapGet("/", GetFilesAsync)
        .Produces<Paginated<Models.Files.File>>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        files.MapPut("/", UpdateAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        files.MapPost("/", CreateAsync)
        .Produces<long>((int)HttpStatusCode.Created)
        .Produces((int)HttpStatusCode.Unauthorized);

        files.MapPost("/data/{id}", AddFileDataAsync)
        .DisableAntiforgery()
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        files.MapDelete("/{id}", DeleteAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        var metrics = files.MapGroup("/metrics").RequireAuthorization();
        metrics.MapGet("/{metricid}", GetMetricFilesAsync)
        .Produces<Models.Files.File[]>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        metrics.MapPost("/{metricid}/{fileid}", LinkMetricAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        metrics.MapDelete("/{metricid}/{fileid}", UnlinkMetricAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        var events = files.MapGroup("/events").RequireAuthorization();
        events.MapGet("/{eventid}", GetEventFilesAsync)
        .Produces<Models.Files.File[]>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        events.MapPost("/{eventid}/{fileid}", LinkEventAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        events.MapDelete("/{eventid}/{fileid}", UnlinkEventAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        return api;
    }

    private static async Task<IResult> AddFileDataAsync([FromForm] IFormFile file, [FromRoute] long id, [FromQuery] long? personId, IUserContext users, IFilesContext files, HttpContext context, WideRequest logger)
    {
        logger.Scope = "files.data.add";
        logger.Set("FileId", id).Set("PersonId", personId).Set("FileLength", file.Length);
        var (error, user) = await users.ValidateUserOrCaregiver(personId, RightType.Edit, context.User);
        if (error is not null)
        {
            return error;
        }
        logger.Set("TargetPersonId", user);

        await using var stream = file.OpenReadStream();
        await using MemoryStream ms = new();
        await stream.CopyToAsync(ms);
        ms.Position = 0;

        await files.SaveDataAsync(id, user, ms.ToArray());
        logger.LogDebug("Added {FileLength} bytes of data to file {FileId}", file.Length, id);
        return TypedResults.NoContent();
    }

    private static async Task<IResult> UnlinkEventAsync(long eventId, long fileId, long? personId, IUserContext users, IFilesContext files, HttpContext context, WideRequest logger)
    {
        logger.Scope = "files.events.unlink";
        logger.Set("EventId", eventId).Set("FileId", fileId).Set("PersonId", personId);
        var (error, user) = await users.ValidateUserOrCaregiver(personId, RightType.Edit, context.User);
        if (error is not null)
        {
            return error;
        }

        await files.UnlinkEventAsync(eventId, fileId, user);
        logger.LogDebug("Unlinked file {FileId} from event {EventId}", fileId, eventId);

        return TypedResults.NoContent();
    }

    private static async Task<IResult> LinkEventAsync(long eventId, long fileId, long? personId, IUserContext users, IFilesContext files, HttpContext context, WideRequest logger)
    {
        logger.Scope = "files.events.link";
        logger.Set("EventId", eventId).Set("FileId", fileId).Set("PersonId", personId);
        var (error, user) = await users.ValidateUserOrCaregiver(personId, RightType.Edit, context.User);
        if (error is not null)
        {
            return error;
        }

        await files.LinkEventAsync(eventId, fileId, user);
        logger.LogDebug("Linked file {FileId} to event {EventId}", fileId, eventId);

        return TypedResults.NoContent();
    }

    private static async Task<IResult> GetEventFilesAsync(long eventId, long? personId, IUserContext users, IFilesContext files, HttpContext context, WideRequest logger)
    {
        logger.Scope = "files.events.list";
        logger.Set("EventId", eventId).Set("PersonId", personId);
        var (error, user) = await users.ValidateUserOrCaregiver(personId, RightType.View, context.User);
        if (error is not null)
        {
            return error;
        }
        logger.Set("TargetPersonId", user);

        var result = await files.GetFilesByEventAsync(eventId, user);
        logger.Set("ResultCount", result.Length);

        return TypedResults.Ok(result);
    }

    private static async Task<IResult> UnlinkMetricAsync(long metricId, long fileId, long? personId, IUserContext users, IFilesContext files, HttpContext context, WideRequest logger)
    {
        logger.Scope = "files.metrics.unlink";
        logger.Set("MetricId", metricId).Set("FileId", fileId).Set("PersonId", personId);
        var (error, user) = await users.ValidateUserOrCaregiver(personId, RightType.Edit, context.User);
        if (error is not null)
        {
            return error;
        }

        await files.UnlinkMetricAsync(metricId, fileId, user);
        logger.LogDebug("Unlinked file {FileId} from metric {MetricId}", fileId, metricId);

        return TypedResults.NoContent();
    }

    private static async Task<IResult> LinkMetricAsync(long metricId, long fileId, long? personId, IUserContext users, IFilesContext files, HttpContext context, WideRequest logger)
    {
        logger.Scope = "files.metrics.link";
        logger.Set("MetricId", metricId).Set("FileId", fileId).Set("PersonId", personId);
        var (error, user) = await users.ValidateUserOrCaregiver(personId, RightType.Edit, context.User);
        if (error is not null)
        {
            return error;
        }

        await files.LinkMetricAsync(metricId, fileId, user);
        logger.LogDebug("Linked file {FileId} to metric {MetricId}", fileId, metricId);

        return TypedResults.NoContent();
    }

    private static async Task<IResult> GetMetricFilesAsync(long metricId, long? personId, IUserContext users, IFilesContext files, HttpContext context, WideRequest logger)
    {
        logger.Scope = "files.metrics.list";
        logger.Set("MetricId", metricId).Set("PersonId", personId);
        var (error, user) = await users.ValidateUserOrCaregiver(personId, RightType.View, context.User);
        if (error is not null)
        {
            return error;
        }

        var result = await files.GetFilesByMetricAsync(metricId, user);
        logger.Set("ResultCount", result.Length);

        return TypedResults.Ok(result);
    }

    private static async Task<IResult> DeleteAsync(long id, long? personId, IUserContext users, IFilesContext files, HttpContext context, WideRequest logger)
    {
        logger.Scope = "files.delete";
        logger.Set("FileId", id).Set("PersonId", personId);
        var (error, user) = await users.ValidateUserOrCaregiver(personId, RightType.Edit, context.User);
        if (error is not null)
        {
            return error;
        }

        await files.DeleteAsync(id, user);
        logger.LogDebug("Deleted file {FileId}", id);

        return TypedResults.NoContent();
    }

    private static async Task<IResult> CreateAsync(CreateFile file, long? personId, IUserContext users, IFilesContext files, HttpContext context, WideRequest logger)
    {
        logger.Scope = "files.create";
        logger.Set("PersonId", personId);
        var (error, user) = await users.ValidateUserOrCaregiver(personId, RightType.Edit, context.User);
        if (error is not null)
        {
            return error;
        }

        var id = await files.CreateAsync(file, user);
        logger.Set("FileId", id);
        logger.LogDebug("Created file {FileId}", id);

        return TypedResults.Created(default(Uri), id);
    }

    private static async Task<IResult> UpdateAsync(UpdateFile file, long? personId, IUserContext users, IFilesContext files, HttpContext context, WideRequest logger)
    {
        logger.Scope = "files.update";
        logger.Set("FileId", file.Id).Set("PersonId", personId);
        var (error, user) = await users.ValidateUserOrCaregiver(personId, RightType.Edit, context.User);
        if (error is not null)
        {
            return error;
        }

        await files.UpdateAsync(file, user);
        logger.LogDebug("Updated file {FileId}", file.Id);

        return TypedResults.NoContent();
    }

    private static async Task<IResult> GetFilesAsync(long? personId, [AsParameters] Pagination pagination, IUserContext users, IFilesContext files, HttpContext context, WideRequest logger)
    {
        logger.Scope = "files.list";
        logger.Set("PersonId", personId).Set("Page", pagination.Page).Set("PageSize", pagination.PageSize);
        var (error, user) = await users.ValidateUserOrCaregiver(personId, RightType.View, context.User);
        if (error is not null)
        {
            return error;
        }

        var result = await files.GetAsync(user, pagination);
        logger.Set("ResultCount", result.Items.Length).Set("TotalCount", result.Count);

        return TypedResults.Ok(result);
    }

    private static async Task<IResult> GetFileAsync(long id, long? personId, IUserContext users, IFilesContext files, HttpContext context, WideRequest logger)
    {
        logger.Scope = "files.get";
        logger.Set("FileId", id).Set("PersonId", personId);
        var (error, user) = await users.ValidateUserOrCaregiver(personId, RightType.View, context.User);
        if (error is not null)
        {
            return error;
        }

        var result = await files.GetAsync(id, user);

        return TypedResults.Ok(result);
    }

    private static async Task<IResult> GetDataAsync(long id, long? personId, IUserContext users, IFilesContext files, HttpContext context, WideRequest logger)
    {
        logger.Scope = "files.data.get";
        logger.Set("FileId", id).Set("PersonId", personId);
        var (error, user) = await users.ValidateUserOrCaregiver(personId, RightType.View, context.User);
        if (error is not null)
        {
            return error;
        }

        var result = await files.GetDataAsync(id, user);
        logger.Set("DataLength", result.Data.Length);

        return TypedResults.Ok(result);
    }
}
