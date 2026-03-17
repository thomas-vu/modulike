using Modi.Api.Contracts.Ingestion;
using Modi.Api.Domain;
using Modi.Api.Persistence;

namespace Modi.Api.Services;

internal sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public string RootPath { get; set; } = "../../../../.artifacts/storage";
}

internal sealed class FeatureOptions
{
    public const string SectionName = "Features";

    public bool UseDeterministicAi { get; set; } = true;
}

internal sealed record StoredDocument(
    string OriginalFileName,
    string StoredFileName,
    string StoragePath,
    string ContentType,
    long SizeBytes);

internal sealed record ClassificationResult(
    string DocumentType,
    double Confidence,
    string Reasoning);

internal sealed record ExtractionResult(
    IReadOnlyDictionary<string, string?> Fields,
    double Confidence,
    string Summary);

internal sealed record KnowledgeArticleMatch(
    Guid Id,
    string Title,
    string Content,
    IReadOnlyCollection<string> Tags,
    double Score);

internal sealed record ValidationResult(
    IReadOnlyCollection<ValidationIssueDto> Issues,
    string Summary)
{
    public bool HasBlockingIssues => Issues.Any(issue => issue.Severity == "blocking");
}

internal sealed record SyncOperationResult(
    Guid ClientRecordId,
    string ClientRecordName,
    Guid AttachedDocumentId,
    Guid ActivityId,
    string Message);

internal interface IDocumentStorage
{
    Task<StoredDocument> SaveUploadAsync(Stream stream, string fileName, string? contentType, CancellationToken cancellationToken);

    Task<Stream> OpenReadAsync(string storagePath, CancellationToken cancellationToken);
}

internal interface IPdfTextExtractor
{
    Task<string> ExtractTextAsync(string storagePath, CancellationToken cancellationToken);
}

internal interface IDocumentClassifier
{
    Task<ClassificationResult> ClassifyAsync(string fileName, string extractedText, CancellationToken cancellationToken);
}

internal interface IFieldExtractor
{
    Task<ExtractionResult> ExtractAsync(string fileName, string extractedText, CancellationToken cancellationToken);
}

internal interface IKnowledgeRetriever
{
    Task<IReadOnlyCollection<KnowledgeArticleMatch>> RetrieveAsync(
        string extractedText,
        IReadOnlyDictionary<string, string?> fields,
        CancellationToken cancellationToken);
}

internal interface IValidationService
{
    Task<ValidationResult> ValidateAsync(
        IReadOnlyDictionary<string, string?> fields,
        IReadOnlyCollection<KnowledgeArticleMatch> articles,
        CancellationToken cancellationToken);
}

internal interface IClientRecordSyncService
{
    Task<SyncOperationResult> SyncAsync(ModiDbContext db, IngestionJob job, CancellationToken cancellationToken);
}

internal interface IIngestionJobProcessor
{
    Task ProcessAsync(Guid jobId, CancellationToken cancellationToken);
}
