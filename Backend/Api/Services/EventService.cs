using System.Text.Json;
using Helse.Api.Data;
using Helse.Api.Data.Models.Persons;
using Helse.Models.Imports;
using Helse.Models.Persons;
using WideLogs;

namespace Helse.Api.Services;

internal interface IEventService
{
    Task<IResult> Revert(long eventId, long historyId, User user);
}

internal class EventService(IEventRepo db, IRequestService request, WideRequest log) : IEventService
{
    private static readonly JsonSerializerOptions _options = new() { PropertyNameCaseInsensitive = true };

    public async Task<IResult> Revert(long eventId, long historyId, User user)
    {
        log.Set("EventId", eventId).Set("HistoryId", historyId);
        var current = await db.GetEvent(eventId);
        if (current is null)
        {
            return TypedResults.NotFound();
        }

        if (current.PersonId != user.PersonId && !await request.ValidateCaregiverAsync(user, current.PersonId, RightType.Edit))
        {
            return TypedResults.Forbid();
        }

        var selected = await db.GetHistory(historyId, eventId);
        if (selected is null)
        {
            return TypedResults.NotFound();
        }

        // Each entry stores only the state after that operation. The preceding entry
        // is therefore the exact state immediately before the selected change.
        var previous = await db.GetPreviousHistory(historyId, eventId);
        if (previous is null)
        {
            return TypedResults.Conflict();
        }

        var targetJson = previous?.NewData;
        if (targetJson is not null)
        {
            var restored = JsonSerializer.Deserialize<Data.Models.Health.Event>(targetJson, _options);
            await using var transaction = await db.BeginTransactionAsync();

            if (restored is null || restored.Id != eventId)
            {
                return TypedResults.Conflict();
            }

            if (current is not null
                && current.PersonId == restored.PersonId
                && current.UserId == restored.UserId
                && current.Start == restored.Start
                && current.Stop == restored.Stop
                && current.Description == restored.Description
                && current.Tag == restored.Tag
                && current.Type == restored.Type
                && current.Source == restored.Source
                && current.Created == restored.Created
                && current.NotificationTime == current.NotificationTime
                && current.SourceId == restored.SourceId)
            {
                await transaction.CommitAsync();
                log.Set("Revert", false);
                return TypedResults.NoContent();
            }

            await db.Update(new Models.Events.UpdateEvent
            {
                Id = restored.Id,
                SourceId = restored.SourceId,
                Type = restored.Type,
                Source = (ImportTypes)restored.Source,
                Tag = restored.Tag,
                Start = restored.Start,
                Stop = restored.Stop,
                Description = restored.Description,
                NotificationTime = restored.NotificationTime
            });
            await transaction.CommitAsync();
            log.Set("Revert", true);
        }

        return TypedResults.NoContent();
    }
}