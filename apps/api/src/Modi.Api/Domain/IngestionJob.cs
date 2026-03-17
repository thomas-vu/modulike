namespace Modi.Api.Domain;

public sealed class IngestionJob
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid DocumentId { get; set; }

    public DocumentAsset Document { get; set; } = null!;

    public string SubmissionType { get; set; } = "quote";

    public IngestionJobStatus Status { get; set; } = IngestionJobStatus.Uploaded;

    public string? Classification { get; set; }

    public double? ClassificationConfidence { get; set; }

    public string? ClassificationReasoning { get; set; }

    public double? OverallConfidence { get; set; }

    public string? ExtractedText { get; set; }

    public string? ExtractedFieldsJson { get; set; }

    public string? ValidationIssuesJson { get; set; }

    public string? KnowledgeMatchesJson { get; set; }

    public string? SyncResultJson { get; set; }

    public string? FailureReason { get; set; }

    public Guid? ClientRecordId { get; set; }

    public ClientRecord? ClientRecord { get; set; }

    public Guid? ActivityId { get; set; }

    public ActivityRecord? Activity { get; set; }

    public Guid? QuoteSubmissionId { get; set; }

    public QuoteSubmission? QuoteSubmission { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<IngestionJobEvent> Events { get; set; } = [];
}
