using LinqToDB.Mapping;

namespace Helse.Api.Data.Models.History;

internal sealed class AuditHistoryRecord
{
    [Column]
    public long Id { get; set; }

    [Column]
    public long RecordId { get; set; }

    [Column]
    public long PersonId { get; set; }

    [Column]
    public long UserId { get; set; }

    [Column]
    public required string Operation { get; set; }

    [Column]
    public DateTime ChangedAt { get; set; }

    [Column]
    public string? NewData { get; set; }
}
