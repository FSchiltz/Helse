using System.Text.Json;
using Helse.Api.Data;
using Helse.Models.Imports;
using Helse.Models.Metrics;

namespace Helse.Api.Logic.Import.Clue;

internal class ClueImporter(Stream file, IEventContext eventDb, IMetricContext metricDb, long user, long patient) : FileImporter(file, eventDb, metricDb, user, patient)
{
    private readonly JsonSerializerOptions _options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public override async Task<ImportsResult> Import(Action<double> progress, CancellationToken token)
    {
        // parse the file as an arry of json object
        var json = await JsonSerializer.DeserializeAsync<ClueItem[]>(File, _options, token);
        if (json is null)
        {
            return new(new(0, 0, 0), new(0, 0, 0));
        }

        var i = 0;
        long skips = 0;
        long adds = 0;
        foreach (var node in json)
        {
            if (token.IsCancellationRequested)
            {
                break;
            }

            if (node.Date is null || node.Value is null || node.Value.Count > 0)
            {
                i++;
                skips++;
                continue;
            }

            foreach (var value in node.Value.Where(x => x.Option is not null))
            {
                var (type, subValue) = GetType(node.Type);
                var metric = new CreateMetric
                {
                    Type = (int)type,
                    SourceId = node.Id + value.Option,
                    Source = ImportTypes.Clue,
                    Date = DateTime.Parse(node.Date),
                    Value = $"{subValue}{value.Option?.Replace('_', ' ')}",
                };
                // import the data
                var added = await ImportMetric(metric);
                if (added)
                {
                    adds++;
                }
                else
                {
                    skips++;
                }
            }

            progress(i / json.Length * 100);
            i++;
        }

        return new(new(adds, skips, 0), new(0, 0, 0));
    }

    private static (MetricTypes, string?) GetType(string? type) => type switch
    {
        "medication" => (MetricTypes.Medication, null),
        "birth_control_ring" => (MetricTypes.Medication, "Birth control ring "),
        "birth_control_pill" => (MetricTypes.Medication, "Birth control pill "),
        "mind" => (MetricTypes.Mood, null),
        "pain" => (MetricTypes.Pain, null),
        "sex_life" => (MetricTypes.Sex, null),
        "stool" => (MetricTypes.Stool, null),
        "energy" => (MetricTypes.Mood, null),
        "spotting" => (MetricTypes.Spotting, null),
        "period" => (MetricTypes.Menstruation, null),
        "discharge" => (MetricTypes.Menstruation, "discharge "),
        "feelings" => (MetricTypes.Mood, null),
        "pms" => (MetricTypes.Pain, "Premenstrual syndrome "),
        "tests" => (MetricTypes.Tests, null),
        _ => throw new InvalidDataException(type),
    };
}