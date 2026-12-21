using LinqToDB.Mapping;

namespace Helse.Api.Data.Models.History;

[Table(Schema = "health")]
internal class EventHistory : AuditHistory;

[Table(Schema = "health")]
internal class MetricHistory : AuditHistory;

internal abstract class AuditHistory
{
    [Column]
    public required long Id { get; set; }

    [Column]
    public required long RecordId { get; set; }

    [Column]
    public required long PersonId { get; set; }

    [Column]
    public required long UserId { get; set; }

    [Column]
    public required string Operation { get; set; }

    [Column]
    public required DateTime ChangedAt { get; set; }

    [Column]
    public string? NewData { get; set; }
}
