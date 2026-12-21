using System.Net;
using Helse.Api.Data;
using Helse.Api.Data.Models.Common;
using Helse.Api.Data.Models.History;
using Helse.Api.Mappers;
using Helse.Api.Services;
using Helse.Models.Common;
using Helse.Models.Imports;
using Helse.Models.Metrics;
using Helse.Models.Persons;
using LinqToDB;
using Microsoft.AspNetCore.Mvc;
using WideLogs;

namespace Helse.Api.Logic;

/// <summary>
/// Logic over the management of the metrics
/// </summary>
internal static class MetricsLogic
{
    public static RouteGroupBuilder MapMetrics(this RouteGroupBuilder api)
    {
        /* Metrics endpoints*/
        var metrics = api.MapGroup("/metrics").RequireAuthorization();

        metrics.MapPut("/{metricId:long}/history/{historyId:long}/revert", RevertHistoryAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Forbidden)
        .Produces((int)HttpStatusCode.NotFound);

        metrics.MapGet("/{metricId:long}/history", GetHistoryAsync)
        .Produces<AuditHistory[]>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        metrics.MapGet("/summary", GetSummaryAsync)
        .Produces<MetricSummaries>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        metrics.MapGet("/", GetAsync)
        .Produces<Metric[]>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        metrics.MapPost("/", CreateAsync)
        .Produces<long>((int)HttpStatusCode.Created)
        .Produces((int)HttpStatusCode.Unauthorized);

        metrics.MapPut("/", UpdateAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        metrics.MapDelete("/{id}", DeleteAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        metrics.MapPut("/update", UpdateBulkAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        metrics.MapPost("/delete", DeleteBulkAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        metrics.MapPost("/search", SearchAsync)
        .Produces<Metric[]>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        metrics.MapPost("/count", CountAsync)
        .Produces<long>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        var metricsType = metrics.MapGroup("/type").RequireAuthorization();
        metricsType.MapPost("/", MetricsLogic.CreateTypeAsync)
        .Produces<long>((int)HttpStatusCode.Created)
        .Produces((int)HttpStatusCode.Unauthorized);

        metricsType.MapPut("/", UpdateTypeAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        metricsType.MapDelete("/{id}", DeleteTypeAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        metricsType.MapGet("/", GetTypeAsync)
        .Produces<List<MetricType>>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        var metricsGroup = metrics.MapGroup("/groups").RequireAuthorization();
        metricsGroup.MapPost("/", CreateGroupAsync)
        .Produces<long>((int)HttpStatusCode.Created)
        .Produces((int)HttpStatusCode.Unauthorized);

        metricsGroup.MapPut("/", UpdateGroupAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        metricsGroup.MapDelete("/{id}", DeleteGroupAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        metricsGroup.MapGet("/", GetGroupsAsync)
        .Produces<List<Group>>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        return api;
    }

    public static async Task<IResult> RevertHistoryAsync(long metricId, long historyId, IRequestService request, IMetricService service, WideRequest logger)
    {
        logger.Scope = "metrics.history.revert";
        var (error, user) = await request.GetUser();
        return error ?? await service.Revert(metricId, historyId, user);
    }

    public static async Task<IResult> GetHistoryAsync(long metricId, IRequestService request, IMetricRepo db, WideRequest logger)
    {
        logger.Scope = "metrics.history";
        logger.Set("MetricId", metricId);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        var current = await db.GetMetric(metricId);
        if (current is null)
        {
            return TypedResults.NotFound();
        }

        if (current.PersonId != user.PersonId && !await request.ValidateCaregiverAsync(user, current.PersonId, RightType.View))
        {
            return TypedResults.Forbid();
        }

        var history = await db.GetHistories(metricId);

        return TypedResults.Ok(history.Select(MetricMapper.Map));
    }

    public static async Task<IResult> GetAsync(int type, DateTime start, DateTime end, long? personId, IRequestService request, IMetricRepo db, WideRequest logger)
    {
        logger.Scope = "metrics.list";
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
        var metrics = await db.GetMetrics(id, type, start, end);
        logger.Set("ResultCount", metrics.Length);

        return TypedResults.Ok(metrics.Select(MetricMapper.Map));
    }

    public static async Task<IResult> GetSummaryAsync(int tile, int type, DateTime start, DateTime end, long? personId, IRequestService request, IMetricRepo db, WideRequest logger)
    {
        logger.Scope = "metrics.summary";
        logger.Set("Tile", tile).Set("Type", type).Set("Start", start).Set("End", end).Set("PersonId", personId);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        if (personId is not null && !await request.ValidateCaregiverAsync(user, personId.Value, RightType.View))
        {
            return TypedResults.Forbid();
        }

        long count = 0;
        var id = personId ?? user.PersonId;
        var metricType = await db.GetMetricType(type) ?? throw new InvalidDataException("Incorrect metric type: " + type);

        Data.Models.Health.Metric[] metrics;
        if (metricType.Type == (long)MetricDataType.Text)
        {
            count = await db.CountMetricsAsync(id, new SearchMetric
            {
                Type = type,
                From = start,
                To = end,
            });

            metrics = await db.GetLastMetrics(id, 3, type, start, end);
        }
        else
        {
            // TODO take into account metric that have a different unit than the parent
            metrics = await db.GetSummaryMetrics(tile, id, type, (MetricSummary)metricType.SummaryType, start, end);
        }
        logger.Set("MetricCount", metrics.Length);

        return TypedResults.Ok(new MetricSummaries
        {
            Metrics = [.. metrics.Select(x => new Metric
            {
                Value = x.Value,
                Date = x.Date,
                Id = x.Id,
                Person = user.PersonId,
                Type = x.Type,
                Tag = x.Tag,
                User = x.UserId,
                Source = (ImportTypes)x.Source,
                SourceId = x.SourceId,
            })],
            Count = count,
        });
    }

    public static async Task<IResult> CreateAsync(CreateMetric metric, long? personId, IRequestService request, IMetricRepo db, ICommonRepo commonDb, WideRequest logger)
    {
        logger.Scope = "metrics.create";
        logger.Set("Type", metric.Type).Set("PersonId", personId);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        if (personId is not null && !await request.ValidateCaregiverAsync(user, personId.Value, RightType.Edit))
        {
            return TypedResults.Forbid();
        }

        // TODO add caching here
        var type = await db.GetMetricType((int)metric.Type);
        Units? unit = null;

        if (metric.Unit is not null)
        {
            unit = await commonDb.GetUnitAsync(metric.Unit.Value);
        }

        Validate(metric, unit, type);

        var targetPersonId = personId ?? user.PersonId;
        var id = await db.Insert(metric, targetPersonId, user.Id);
        logger.Set("MetricId", id).Set("TargetPersonId", targetPersonId);
        logger.LogDebug("Created metric {MetricId} for person {PersonId}", id, targetPersonId);

        return TypedResults.Created(default(Uri), id);
    }

    private static void Validate(CreateMetric metric, Units? unit, Data.Models.Health.MetricType? type)
    {
        if (type == null)
        {
            throw new InvalidDataException("Type not found");
        }

        if ((MetricDataType)type.Type == MetricDataType.Number && !double.TryParse(metric.Value, out var _))
        {
            throw new InvalidDataException("The metric value is not a number");
        }

        if ((MetricDataType)type.Type == MetricDataType.NumberRange)
        {
            var split = metric.Value.Split(';');
            if (split.Length < type.ValueCount)
            {
                throw new InvalidDataException($"The metric should have at least {type.ValueCount} value separated by a ';'");
            }

            if (split.Any(x => !double.TryParse(x, out var _)))
            {
                throw new InvalidDataException("The value of the metric should be numbers");
            }
        }

        if (metric.Unit is not null)
        {
            ArgumentNullException.ThrowIfNull(unit);

            if (unit.Type != type.UnitObject?.Type)
            {
                throw new InvalidDataException("The metric unit is not in the correct type");
            }
        }
    }

    public static async Task<IResult> UpdateAsync(UpdateMetric metric, IRequestService request, IMetricRepo db, ICommonRepo commonDb, WideRequest logger)
    {
        logger.Scope = "metrics.update";
        logger.Set("MetricId", metric.Id).Set("Type", metric.Type);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        var existing = await db.GetMetric(metric.Id) ?? throw new InvalidDataException("Id not found");
        if (existing.PersonId != user.PersonId && !await request.ValidateCaregiverAsync(user, existing.PersonId, RightType.Edit))
        {
            return TypedResults.Forbid();
        }

        var type = await db.GetMetricType((int)metric.Type);
        Units? unit = null;

        if (metric.Unit is not null)
        {
            unit = await commonDb.GetUnitAsync(metric.Unit.Value);
        }
        Validate(metric, unit, type);

        await db.Update(metric);
        logger.Set("TargetPersonId", existing.PersonId);
        logger.LogDebug("Updated metric {MetricId}", metric.Id);

        return TypedResults.NoContent();
    }

    public static async Task<IResult> DeleteAsync(long id, long? personId, IRequestService request, IMetricRepo db, WideRequest logger)
    {
        logger.Scope = "metrics.delete";
        logger.Set("MetricId", id).Set("PersonId", personId);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        if (personId is not null && !await request.ValidateCaregiverAsync(user, personId.Value, RightType.Edit))
        {
            return TypedResults.Forbid();
        }

        var targetPersonId = personId ?? user.PersonId;
        await db.DeleteMetric(id, targetPersonId);
        logger.Set("TargetPersonId", targetPersonId);
        logger.LogDebug("Deleted metric {MetricId} for person {PersonId}", id, targetPersonId);

        return TypedResults.NoContent();
    }

    public static async Task<IResult> GetTypeAsync(bool? all, long? group, IMetricRepo db, WideRequest logger)
    {
        logger.Scope = "metrics.types.list";
        logger.Set("All", all).Set("GroupId", group);
        var types = await db.GetMetricTypes(all, group);
        logger.Set("Count", types.Length);
        return TypedResults.Ok(types.Select(x => new MetricType
        {
            Name = x.Name,
            Description = x.Description,
            SummaryType = (MetricSummary)x.SummaryType,
            Type = (MetricDataType)x.Type,
            Unit = x.UnitObject?.ToUnit() ?? throw new InvalidDataException("Missing Unit"),
            Id = x.Id,
            Visible = x.Visible,
            UserEditable = x.UserEditable,
            ShowOnDashboard = x.ShowOnDashboard,
            GroupId = x.GroupId,
            ValueCount = x.ValueCount,
            TimeDifference = x.TimeDifference,
        }));
    }

    public static async Task<IResult> CreateTypeAsync(CreateMetricType metric, IRequestService request, IMetricRepo db, WideRequest logger)
    {
        logger.Scope = "metrics.types.create";
        var admin = await request.IsAdmin();
        if (admin is not null)
        {
            return admin;
        }

        Validate(metric);

        var id = await db.Insert(metric);
        logger.Set("MetricTypeId", id);
        logger.LogDebug("Created metric type {MetricTypeId}", id);

        return TypedResults.Created(default(Uri), id);
    }

    private static void Validate(CreateMetricType metric)
    {
        if (metric.Type != MetricDataType.Number && metric.SummaryType != MetricSummary.Latest)
        {
            throw new InvalidDataException("Only number can be have different summary than text");
        }

        if (metric.Type == MetricDataType.NumberRange && metric.ValueCount < 2)
        {
            throw new InvalidDataException("Number range needs at least 2 values");
        }
    }

    public static async Task<IResult> UpdateTypeAsync(UpdateMetricType metric, IRequestService request, IMetricRepo db, WideRequest logger)
    {
        logger.Scope = "metrics.types.update";
        logger.Set("MetricTypeId", metric.Id);
        var admin = await request.IsAdmin();
        if (admin is not null)
        {
            return admin;
        }

        Validate(metric);

        await db.Update(metric);
        logger.LogDebug("Updated metric type {MetricTypeId}", metric.Id);

        return TypedResults.NoContent();
    }

    public static async Task<IResult> DeleteTypeAsync(long id, IRequestService request, IMetricRepo db, WideRequest logger)
    {
        logger.Scope = "metrics.types.delete";
        logger.Set("MetricTypeId", id);
        var admin = await request.IsAdmin();
        if (admin is not null)
        {
            return admin;
        }

        var count = await db.DeleteMetricType(id);
        logger.Set("AffectedCount", count);

        if (count == 1)
        {
            logger.LogDebug("Deleted metric type {MetricTypeId}", id);
            return TypedResults.NoContent();
        }
        else
        {
            return TypedResults.BadRequest();
        }
    }

    public static async Task<IResult> GetGroupsAsync(IMetricRepo db, WideRequest logger)
    {
        logger.Scope = "metrics.groups.list";
        var groups = await db.GetMetricGroups();
        logger.Set("Count", groups.Length);
        return TypedResults.Ok(groups.Select(metric => new Group
        {
            Name = metric.Name,
            Description = metric.Description,
            ShowOnDashboard = metric.ShowOnDashboard,
            ShowTitle = metric.ShowTitle,
            Id = metric.Id,
        }));
    }

    public static async Task<IResult> DeleteBulkAsync([FromBody] long[] ids, long? person, IRequestService request, IMetricRepo events, WideRequest logger)
    {
        logger.Scope = "metrics.delete-bulk";
        logger.Set("Count", ids.Length).Set("PersonId", person);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        person ??= user.PersonId;
        logger.Set("TargetPersonId", person);
        if (user.PersonId != person && !await request.ValidateCaregiverAsync(user, person.Value, RightType.Edit))
        {
            return TypedResults.Forbid();
        }

        await events.DeleteMetrics(ids, person.Value);
        logger.LogDebug("Deleted {Count} metrics for person {PersonId}", ids.Length, person.Value);

        return TypedResults.NoContent();
    }

    public static async Task<IResult> UpdateBulkAsync(PatchMetric metric, long? personId, IRequestService request, IMetricRepo metrics, WideRequest logger)
    {
        logger.Scope = "metrics.update-bulk";
        logger.Set("Type", metric.Type).Set("PersonId", personId);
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

        var type = await metrics.GetMetricType((int)metric.Type);
        Validate(metric, null, type);
        await metrics.UpdateBulk(metric, personId.Value);
        logger.LogDebug("Updated metrics of type {MetricTypeId} for person {PersonId}", metric.Type, personId.Value);

        return TypedResults.NoContent();
    }

    public static async Task<IResult> CreateGroupAsync(CreateGroup metric, IRequestService request, IMetricRepo db, WideRequest logger)
    {
        logger.Scope = "metrics.groups.create";
        var admin = await request.IsAdmin();
        if (admin is not null)
        {
            return admin;
        }

        var id = await db.Insert(metric);
        logger.Set("GroupId", id);
        logger.LogDebug("Created metric group {GroupId}", id);

        return TypedResults.Created(default(Uri), id);
    }

    public static async Task<IResult> UpdateGroupAsync(UpdateGroup metric, IRequestService request, IMetricRepo db, WideRequest logger)
    {
        logger.Scope = "metrics.groups.update";
        logger.Set("GroupId", metric.Id);
        var admin = await request.IsAdmin();
        if (admin is not null)
        {
            return admin;
        }

        await db.Update(metric);

        return TypedResults.NoContent();
    }

    public static async Task<IResult> DeleteGroupAsync(long id, IRequestService request, IMetricRepo db, WideRequest logger)
    {
        logger.Scope = "metrics.groups.delete";
        logger.Set("GroupId", id);
        var admin = await request.IsAdmin();
        if (admin is not null)
        {
            return admin;
        }

        var count = await db.DeleteMetricGroup(id);
        logger.Set("AffectedCount", count);

        if (count == 1)
        {
            logger.LogDebug("Deleted metric group {GroupId}", id);
            return TypedResults.NoContent();
        }
        else
        {
            return TypedResults.BadRequest();
        }
    }

    internal static async Task<IResult> SearchAsync(SearchMetric search, long? personId, [AsParameters] Pagination pagination, IRequestService request, IMetricRepo db, WideRequest logger)
    {
        logger.Scope = "metrics.search";
        logger.Set("Type", search.Type).Set("PersonId", personId).Set("Page", pagination.Page).Set("PageSize", pagination.PageSize);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        var type = await db.GetMetricType(search.Type);
        if (type is null)
        {
            return TypedResults.BadRequest("Wrong metric type");
        }

        var validation = Validate(search, type);
        if (validation is not null)
        {
            return validation;
        }

        if (personId is not null && !await request.ValidateCaregiverAsync(user, personId.Value, RightType.View))
        {
            return TypedResults.Forbid();
        }

        var id = personId ?? user.PersonId;

        var results = await db.SearchMetricsAsync(id, search, pagination);
        logger.Set("ResultCount", results.Length);
        return TypedResults.Ok(results.Select(MetricMapper.Map));
    }

    internal static async Task<IResult> CountAsync(SearchMetric search, long? personId, IRequestService request, IMetricRepo db, WideRequest logger)
    {
        logger.Scope = "metrics.count";
        logger.Set("Type", search.Type).Set("PersonId", personId);
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        var type = await db.GetMetricType(search.Type);
        if (type is null)
        {
            return TypedResults.BadRequest("Wrong metric type");
        }

        var validation = Validate(search, type);
        if (validation is not null)
        {
            return validation;
        }

        if (personId is not null && !await request.ValidateCaregiverAsync(user, personId.Value, RightType.View))
        {
            return TypedResults.Forbid();
        }

        var id = personId ?? user.PersonId;

        var results = await db.CountMetricsAsync(id, search);
        logger.Set("ResultCount", results);
        return TypedResults.Ok(results);
    }

    private static IResult? Validate(SearchMetric search, Data.Models.Health.MetricType type)
    {
        if (search.Value is not null)
        {
            // search by value
            if (type.Type != (int)MetricDataType.Text)
            {
                return TypedResults.BadRequest("Search by value is only for text metrics");
            }
        }
        else if (search.MaxValue is not null || search.MinValue is not null)
        {
            if (type.Type != (int)MetricDataType.Number)
            {
                return TypedResults.BadRequest("Search over values is only for number metrics");
            }
        }
        else if (search.IsTrue is not null)
        {
            if (type.Type != (int)MetricDataType.Bool)
            {
                return TypedResults.BadRequest("Search over bool is only for bool metrics");
            }
        }
        else
        {
            return TypedResults.NotFound();
        }

        return null;
    }
}