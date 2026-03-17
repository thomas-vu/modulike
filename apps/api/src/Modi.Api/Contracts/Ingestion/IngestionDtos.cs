namespace Modi.Api.Contracts.Ingestion;

public sealed record IngestionJobSummaryDto(
    Guid Id,
    string FileName,
    string SubmissionType,
    string Status,
    string? Classification,
    double? Confidence,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record IngestionJobDetailsDto(
    Guid Id,
    string FileName,
    string SubmissionType,
    string Status,
    string? Classification,
    double? Confidence,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<StageStatusDto> Stages,
    IReadOnlyDictionary<string, string?> ExtractedFields,
    IReadOnlyList<ValidationIssueDto> ValidationIssues,
    SyncResultDto? SyncResult,
    QuoteSubmissionDto? QuoteSubmission,
    string? ProcessingMessage,
    string? SourceTextPreview);

public sealed record StageStatusDto(
    string Name,
    string Status,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    string? Message);

public sealed record ValidationIssueDto(
    string Field,
    string Severity,
    string Message,
    double? Confidence);

public sealed record SyncResultDto(
    Guid? ClientRecordId,
    string? ClientRecordName,
    Guid? AttachedDocumentId,
    Guid? ActivityId,
    Guid? QuoteSubmissionId,
    string? Status,
    string? Message);

public sealed record QuoteSubmissionDto(
    Guid? Id,
    string? Status,
    string InsuredName,
    string BrokerName,
    string BrokerEmail,
    string EffectiveDate,
    string BusinessDescription,
    string RiskAddress,
    string CoverageType,
    string RequestedLimit,
    string Deductible,
    string PriorLossesDeclared);
