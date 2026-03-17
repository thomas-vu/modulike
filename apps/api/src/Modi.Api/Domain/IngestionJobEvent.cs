namespace Modi.Api.Domain;

public sealed class IngestionJobEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid IngestionJobId { get; set; }

    public IngestionJob IngestionJob { get; set; } = null!;

    public IngestionJobStatus Status { get; set; }

    public string? Notes { get; set; }

    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}
