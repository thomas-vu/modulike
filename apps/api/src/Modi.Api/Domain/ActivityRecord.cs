namespace Modi.Api.Domain;

public sealed class ActivityRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ClientRecordId { get; set; }

    public ClientRecord ClientRecord { get; set; } = null!;

    public Guid? DocumentId { get; set; }

    public DocumentAsset? Document { get; set; }

    public string ActivityType { get; set; } = "DocumentIngested";

    public string Summary { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
