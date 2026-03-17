namespace Modi.Api.Domain;

public enum DocumentPurpose
{
    Upload = 1,
    Attachment = 2,
}

public enum IngestionJobStatus
{
    Uploaded = 1,
    Classified = 2,
    Extracted = 3,
    Validated = 4,
    NeedsReview = 5,
    Synced = 6,
    QuoteGenerated = 7,
    Failed = 8,
    Unsupported = 9,
}
