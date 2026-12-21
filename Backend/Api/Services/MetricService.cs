using System.Text.Json;
using Helse.Api.Data;
using Helse.Api.Data.Models.Persons;
using Helse.Models.Imports;
using Helse.Models.Persons;
using WideLogs;

namespace Helse.Api.Services;

internal interface IMetricService
{
    Task<IResult> Revert(long metricId, long historyId, User user);
}

internal class MetricService(IMetricRepo db, IRequestService request, WideRequest log) : IMetricService
{
    private static readonly JsonSerializerOptions _options = new() { PropertyNameCaseInsensitive = true };

    public async Task<IResult> Revert(long metricId, long historyId, User user)
    {
        log.Set("MetricId", metricId).Set("HistoryId", historyId);
        var current = await db.GetMetric(metricId);
        if (current is null)
        {
            return TypedResults.NotFound();
        }

        if (current.PersonId != user.PersonId && !await request.ValidateCaregiverAsync(user, current.PersonId, RightType.Edit))
        {
            return TypedResults.Forbid();
        }

        var selected = await db.GetHistory(historyId, metricId);
        if (selected is null)
        {
            return TypedResults.NotFound();
        }

        // Each entry stores only the state after that operation. The preceding entry
        // is therefore the exact state immediately before the selected change.
        var previous = await db.GetPreviousHistory(historyId, metricId);
        if (previous is null)
        {
            return TypedResults.Conflict();
        }

        var targetJson = previous?.NewData;
        if (targetJson is not null)
        {
            var restored = JsonSerializer.Deserialize<Data.Models.Health.Metric>(targetJson, _options);
            await using var transaction = await db.BeginTransactionAsync();

            if (restored is null || restored.Id != metricId)
            {
                return TypedResults.Conflict();
            }

            if (current is not null
                && current.PersonId == restored.PersonId
                && current.UserId == restored.UserId
                && current.Date == restored.Date
                && current.Value == restored.Value
                && current.Tag == restored.Tag
                && current.Type == restored.Type
                && current.Source == restored.Source
                && current.Created == restored.Created
                && current.SourceId == restored.SourceId
                && current.Unit == restored.Unit)
            {
                await transaction.CommitAsync();
                log.Set("Revert", false);
                return TypedResults.NoContent();
            }

            await db.Update(new Models.Metrics.UpdateMetric
            {
                Date = restored.Date,
                Id = restored.Id,
                SourceId = restored.SourceId,
                Type = restored.Type,
                Value = restored.Value,
                Source = (ImportTypes)restored.Source,
                Tag = restored.Tag,
                Unit = restored.Unit
            });
            await transaction.CommitAsync();
            log.Set("Revert", true);
        }

        return TypedResults.NoContent();
    }
}