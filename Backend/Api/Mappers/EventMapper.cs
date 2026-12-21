using System.Text.Json;
using Helse.Api.Data.Helpers;
using Helse.Api.Data.Models.Health;
using Helse.Api.Data.Models.History;
using Helse.Models.Imports;

namespace Helse.Api.Mappers;

internal static class EventMapper
{
    internal static Helse.Models.Events.EventHistory Map(EventHistory x)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
        };

        options.Converters.Add(new RobustDateTimeConverter());

        var m = x.NewData is not null ? JsonSerializer.Deserialize<Event>(x.NewData, options) : null;
        return new()
        {
            Id = x.Id,
            ChangedAt = x.ChangedAt,
            Operation = x.Operation,
            PersonId = x.PersonId,
            RecordId = x.RecordId,
            UserId = x.UserId,
            NewData = m is not null ? Map(m) : null,
        };
    }

    internal static Helse.Models.Events.EventType Map(EventType x)
    {
        return new()
        {
            Name = x.Name,
            Description = x.Description,
            Id = x.Id,
            StandAlone = x.StandAlone,
            Visible = x.Visible,
            UserEditable = x.UserEditable,
            TimeDifference = x.TimeDifference,
            GroupId = x.GroupId,
        };
    }

    internal static Models.Events.Event Map(Event x)
    {
        return new()
        {
            Id = x.Id,
            Type = x.Type,
            Description = x.Description,
            Person = x.PersonId,
            Stop = x.Stop,
            Start = x.Start,
            Valid = x.Valid,
            NotificationTime = x.NotificationTime,
            Source = (ImportTypes)x.Source,
            SourceId = x.SourceId,
            Tag = x.Tag,
        };
    }
}
