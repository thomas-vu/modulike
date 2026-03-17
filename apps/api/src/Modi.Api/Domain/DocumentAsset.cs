namespace Modi.Api.Domain;

public sealed class DocumentAsset
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string OriginalFileName { get; set; } = string.Empty;

    public string StoredFileName { get; set; } = string.Empty;

    public string StoragePath { get; set; } = string.Empty;

    public string ContentType { get; set; } = "application/pdf";

    public long SizeBytes { get; set; }

    public DocumentPurpose Purpose { get; set; } = DocumentPurpose.Upload;

    public Guid? AttachedClientRecordId { get; set; }

    public ClientRecord? AttachedClientRecord { get; set; }

    public DateTimeOffset UploadedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<IngestionJob> IngestionJobs { get; set; } = [];
}
