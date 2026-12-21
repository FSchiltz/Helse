namespace Helse.Models.Metrics;

public abstract class AuditHistory<T>
{
    public required long Id { get; set; }

    public required long RecordId { get; set; }

    public required long PersonId { get; set; }

    public required long UserId { get; set; }

    public required string Operation { get; set; }

    public required DateTime ChangedAt { get; set; }

    public T? NewData { get; set; }
}
