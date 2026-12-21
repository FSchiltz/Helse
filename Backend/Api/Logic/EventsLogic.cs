using System.Net;
using Helse.Api.Data;
using Helse.Api.Data.Models.History;
using Helse.Api.Helpers;
using Helse.Api.Mappers;
using Helse.Api.Services;
using Helse.Models.Common;
using Helse.Models.Events;
using Helse.Models.Persons;
using LinqToDB;
using Microsoft.AspNetCore.Mvc;
using WideLogs;

namespace Helse.Api.Logic;

/// <summary>
/// Logic over the management of the metrics
/// </summary>
internal static class EventsLogic
{
    public static RouteGroupBuilder MapEvents(this RouteGroupBuilder api)
    {
        /* Events endpoints*/
        var events = api.MapGroup("/events").RequireAuthorization();

        events.MapPut("/{eventId:long}/history/{historyId:long}/revert", RevertHistoryAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Forbidden)
        .Produces((int)HttpStatusCode.NotFound);

        events.MapGet("/{eventId:long}/history", GetHistoryAsync)
        .Produces<AuditHistory[]>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        events.MapGet("/summary", GetSummaryAsync)
        .Produces<EventStats>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        events.MapGet("/", GetAsync)
        .Produces<List<Event>>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        events.MapPost("/", CreateAsync)
        .Produces<long>((int)HttpStatusCode.Created)
        .Produces((int)HttpStatusCode.Unauthorized);

        events.MapPut("/", UpdateAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        events.MapDelete("/{id}", DeleteAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        events.MapPut("/update", UpdateBulkAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        events.MapPost("/delete", DeleteBulkAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        events.MapPost("/search", SearchAsync)
        .Produces<Event[]>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        events.MapPost("/count", CountAsync)
        .Produces<long>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        var eventsType = events.MapGroup("/type").RequireAuthorization();
        eventsType.MapPost("/", CreateTypeAsync)
        .Produces<long>((int)HttpStatusCode.Created)
        .Produces((int)HttpStatusCode.Unauthorized);

        eventsType.MapPut("/", UpdateTypeAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        eventsType.MapDelete("/{id}", DeleteTypeAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        eventsType.MapGet("/", GetTypeAsync)
        .Produces<List<EventType>>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        return api;
    }

    public static async Task<IResult> RevertHistoryAsync(long eventId, long historyId, long? personId, IRequestService request, IEventService db, WideRequest logger)
    {
        logger.Scope = "events.history.revert";
        var (error, user) = await request.GetUser();
        return error ?? await db.Revert(eventId, historyId, user);
    }

    public static async Task<IResult> GetHistoryAsync(long eventId, IRequestService request, IEventRepo db, WideRequest logger)
    {
        logger.Scope = "events.history";
        logger.Set("EventId", eventId);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        var current = await db.GetEvent(eventId);
        if (current is null)
        {
            return TypedResults.NotFound();
        }

        if (current.PersonId != user.PersonId && !await request.ValidateCaregiverAsync(user, current.PersonId, RightType.View))
        {
            return TypedResults.Forbid();
        }

        var history = await db.GetHistory(eventId);

        return TypedResults.Ok(history.Select(EventMapper.Map));
    }

    public static async Task<IResult> GetAsync(int type, DateTime start, DateTime end, long? personId, IRequestService request, IEventRepo events, WideRequest logger)
    {
        logger.Scope = "events.list";
        logger.Set("Type", type).Set("Start", start).Set("End", end).Set("PersonId", personId);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        if (personId is not null && !await request.ValidateCaregiverAsync(user, personId.Value, RightType.View))
        {
            return TypedResults.Forbid();
        }

        var id = personId ?? user.PersonId;

        var data = await events.GetEvents(id, type, start, end);
        logger.Set("ResultCount", data.Length);
        var result = data.Select(EventMapper.Map);

        return TypedResults.Ok(result);
    }

    public static async Task<IResult> GetSummaryAsync(int type, DateTime start, DateTime end, long? personId, IRequestService request, IEventRepo events, WideRequest logger)
    {
        logger.Scope = "events.summary";
        logger.Set("Type", type).Set("Start", start).Set("End", end).Set("PersonId", personId);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        if (personId is not null && !await request.ValidateCaregiverAsync(user, personId.Value, RightType.View))
        {
            return TypedResults.Forbid();
        }

        var id = personId ?? user.PersonId;

        var data = await events.GetEvents(id, type, start, end);
        logger.Set("ResultCount", data.Length);

        return TypedResults.Ok(data.Summarize(start, end));
    }

    public static async Task<IResult> CreateAsync(CreateEvent e, long? personId, IRequestService request, IEventRepo events, WideRequest logger)
    {
        logger.Scope = "events.create";
        logger.Set("Type", e.Type).Set("PersonId", personId);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        if (personId is not null && !await request.ValidateCaregiverAsync(user, personId.Value, RightType.Edit))
        {
            return TypedResults.Forbid();
        }

        Validate(e);

        var targetPersonId = personId ?? user.PersonId;
        var id = await events.Insert(e, targetPersonId, user.Id);
        logger.Set("EventId", id).Set("TargetPersonId", targetPersonId);
        logger.LogDebug("Created event {EventId} for person {PersonId}", id, targetPersonId);

        return TypedResults.Created(default(Uri), id);
    }

    private static void Validate(BaseEvent e)
    {
        if (e.Stop < e.Start)
        {
            throw new InvalidDataException("The end date must be before the start");
        }
    }

    public static async Task<IResult> UpdateAsync(UpdateEvent e, IRequestService request, IEventRepo events, WideRequest logger)
    {
        logger.Scope = "events.update";
        logger.Set("EventId", e.Id);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        var existing = await events.GetEvent(e.Id) ?? throw new InvalidDataException("Id not found");

        if (existing.PersonId != user.PersonId && !await request.ValidateCaregiverAsync(user, existing.PersonId, RightType.Edit))
        {
            return TypedResults.Forbid();
        }

        Validate(e);
        await events.Update(e);
        logger.LogDebug("Updated event {EventId}", e.Id);

        return TypedResults.NoContent();
    }

    public static async Task<IResult> UpdateBulkAsync(PatchEvent e, long? personId, IRequestService request, IEventRepo events, WideRequest logger)
    {
        logger.Scope = "events.update-bulk";
        logger.Set("PersonId", personId);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        personId ??= user.PersonId;
        logger.Set("TargetPersonId", personId);

        if (personId != user.PersonId && !await request.ValidateCaregiverAsync(user, personId.Value, RightType.Edit))
        {
            return TypedResults.Forbid();
        }

        Validate(e);
        await events.UpdateBulk(e, personId.Value);
        logger.LogDebug("Updated events for person {PersonId}", personId.Value);

        return TypedResults.NoContent();
    }

    public static async Task<IResult> DeleteAsync(long id, IRequestService request, IEventRepo events, WideRequest logger)
    {
        logger.Scope = "events.delete";
        logger.Set("EventId", id);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        await using var transaction = await events.BeginTransactionAsync();

        var existing = await events.GetEvent(id);

        if (existing is null)
        {
            logger.Set("Outcome", "NotFound");
            return TypedResults.NoContent();
        }

        if (user.PersonId != existing.PersonId && !await request.ValidateCaregiverAsync(user, existing.PersonId, RightType.Edit))
        {
            return TypedResults.Forbid();
        }

        await events.DeleteEvent(id);

        await transaction.CommitAsync();
        logger.LogDebug("Deleted event {EventId}", id);

        return TypedResults.NoContent();
    }

    public static async Task<IResult> DeleteBulkAsync([FromBody] long[] ids, long? person, IRequestService request, IEventRepo events, WideRequest logger)
    {
        logger.Scope = "events.delete-bulk";
        logger.Set("Count", ids.Length).Set("PersonId", person);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        person ??= user.PersonId;
        if (user.PersonId != person && !await request.ValidateCaregiverAsync(user, person.Value, RightType.Edit))
        {
            return TypedResults.Forbid();
        }

        await events.DeleteEvents(ids, person.Value);
        logger.Set("TargetPersonId", person.Value);
        logger.LogDebug("Deleted {Count} events for person {PersonId}", ids.Length, person.Value);

        return TypedResults.NoContent();
    }

    public static async Task<IResult> GetTypeAsync(bool? all, IEventRepo events, WideRequest logger)
    {
        logger.Scope = "events.types.list";
        logger.Set("All", all);
        var types = await events.GetEventTypes(all);
        logger.Set("Count", types.Length);
        return TypedResults.Ok(types.Select(EventMapper.Map));
    }

    public static async Task<IResult> CreateTypeAsync(CreateEventType type, IRequestService request, IEventRepo events, WideRequest logger)
    {
        logger.Scope = "events.types.create";
        var admin = await request.IsAdmin();
        if (admin is not null)
        {
            return admin;
        }

        var id = await events.Insert(type);
        logger.Set("EventTypeId", id);
        logger.LogDebug("Created event type {EventTypeId}", id);

        return TypedResults.Created(default(Uri), id);
    }

    public static async Task<IResult> UpdateTypeAsync(UpdateEventType type, IRequestService request, IEventRepo events, WideRequest logger)
    {
        logger.Scope = "events.types.update";
        logger.Set("EventTypeId", type.Id);
        var admin = await request.IsAdmin();
        if (admin is not null)
        {
            return admin;
        }

        await events.Update(type);
        logger.LogDebug("Updated event type {EventTypeId}", type.Id);

        return TypedResults.NoContent();
    }

    public static async Task<IResult> DeleteTypeAsync(long id, IRequestService request, IEventRepo events, WideRequest logger)
    {
        logger.Scope = "events.types.delete";
        logger.Set("EventTypeId", id);
        var admin = await request.IsAdmin();
        if (admin is not null)
        {
            return admin;
        }

        var count = await events.DeleteEventType(id);
        logger.Set("AffectedCount", count);

        if (count == 1)
        {
            logger.LogDebug("Deleted event type {EventTypeId}", id);
            return TypedResults.NoContent();
        }
        else
        {
            return TypedResults.BadRequest();
        }
    }

    internal static async Task<IResult> SearchAsync(SearchEvent search, long? personId, [AsParameters] Pagination pagination, IRequestService request, IEventRepo db, WideRequest logger)
    {
        logger.Scope = "events.search";
        logger.Set("Type", search.Type).Set("PersonId", personId).Set("Page", pagination.Page).Set("PageSize", pagination.PageSize);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        if (personId is not null && !await request.ValidateCaregiverAsync(user, personId.Value, RightType.View))
        {
            return TypedResults.Forbid();
        }

        var id = personId ?? user.PersonId;

        var results = await db.SearchEventsAsync(id, search, pagination);
        logger.Set("ResultCount", results.Length);
        return TypedResults.Ok(results.Select(EventMapper.Map));
    }

    internal static async Task<IResult> CountAsync(SearchEvent search, long? personId, IRequestService request, IEventRepo db, WideRequest logger)
    {
        logger.Scope = "events.count";
        logger.Set("Type", search.Type).Set("PersonId", personId);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        if (personId is not null && !await request.ValidateCaregiverAsync(user, personId.Value, RightType.View))
        {
            return TypedResults.Forbid();
        }

        var id = personId ?? user.PersonId;

        var results = await db.CountEventsAsync(id, search);
        logger.Set("ResultCount", results);
        return TypedResults.Ok(results);
    }
}