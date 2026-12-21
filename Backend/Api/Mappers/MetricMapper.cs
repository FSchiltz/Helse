using System.Text.Json;
using Helse.Api.Data.Helpers;
using Helse.Api.Data.Models.Health;
using Helse.Api.Data.Models.History;
using Helse.Models.Imports;

namespace Helse.Api.Mappers;

internal static class MetricMapper
{
    internal static Helse.Models.Metrics.MetricHistory Map(MetricHistory x)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        options.Converters.Add(new RobustDateTimeConverter());

        var m = x.NewData is not null ? JsonSerializer.Deserialize<Metric>(x.NewData, options) : null;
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

    internal static Helse.Models.Metrics.Metric Map(Metric x)
    {
        return new Helse.Models.Metrics.Metric()
        {
            Value = x.Value,
            Date = x.Date,
            Id = x.Id,
            Person = x.PersonId,
            SourceId = x.SourceId,
            Type = x.Type,
            Source = (ImportTypes)x.Source,
            Tag = x.Tag,
            Unit = x.UnitObject.ToUnit(),
        };
    }
}
