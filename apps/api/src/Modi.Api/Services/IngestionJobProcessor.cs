using Microsoft.EntityFrameworkCore;
using Modi.Api.Contracts.Ingestion;
using Modi.Api.Domain;
using Modi.Api.Infrastructure;
using Modi.Api.Persistence;

namespace Modi.Api.Services;

internal sealed class IngestionJobProcessor(
    ModiDbContext db,
    ILogger<IngestionJobProcessor> logger,
    IPdfTextExtractor pdfTextExtractor,
    IDocumentClassifier documentClassifier,
    IFieldExtractor fieldExtractor,
    IKnowledgeRetriever knowledgeRetriever,
    IValidationService validationService,
    IClientRecordSyncService clientRecordSyncService) : IIngestionJobProcessor
{
    public async Task ProcessAsync(Guid jobId, CancellationToken cancellationToken)
    {
        var job = await db.IngestionJobs
            .Include(candidate => candidate.Document)
            .Include(candidate => candidate.Events)
            .Include(candidate => candidate.QuoteSubmission)
            .FirstOrDefaultAsync(candidate => candidate.Id == jobId, cancellationToken);

        if (job is null)
        {
            logger.LogWarning("Attempted to process job {JobId}, but it no longer exists.", jobId);
            return;
        }

        try
        {
            job.ExtractedText = await pdfTextExtractor.ExtractTextAsync(job.Document.StoragePath, cancellationToken);

            var classification = await documentClassifier.ClassifyAsync(
                job.Document.OriginalFileName,
                job.ExtractedText,
                cancellationToken);

            job.Classification = classification.DocumentType;
            job.ClassificationConfidence = classification.Confidence;
            job.ClassificationReasoning = classification.Reasoning;
            job.OverallConfidence = classification.Confidence;
            await SetStatusAsync(job, IngestionJobStatus.Classified, classification.Reasoning, cancellationToken);

            if (!string.Equals(classification.DocumentType, "QuoteSubmission", StringComparison.Ordinal))
            {
                job.FailureReason = classification.Reasoning;
                await SetStatusAsync(job, IngestionJobStatus.Unsupported, classification.Reasoning, cancellationToken);
                return;
            }

            var extraction = await fieldExtractor.ExtractAsync(
                job.Document.OriginalFileName,
                job.ExtractedText,
                cancellationToken);

            job.ExtractedFieldsJson = JsonDefaults.Serialize(extraction.Fields);
            job.OverallConfidence = Math.Round(((classification.Confidence + extraction.Confidence) / 2d), 4);
            await SetStatusAsync(job, IngestionJobStatus.Extracted, extraction.Summary, cancellationToken);

            var articleMatches = await knowledgeRetriever.RetrieveAsync(
                job.ExtractedText,
                extraction.Fields,
                cancellationToken);

            job.KnowledgeMatchesJson = JsonDefaults.Serialize(articleMatches.Select(match => new
            {
                match.Id,
                match.Title,
                match.Score,
                Tags = match.Tags,
            }));

            var validation = await validationService.ValidateAsync(extraction.Fields, articleMatches, cancellationToken);
            job.ValidationIssuesJson = JsonDefaults.Serialize(validation.Issues);
            await SetStatusAsync(job, IngestionJobStatus.Validated, validation.Summary, cancellationToken);

            if (validation.HasBlockingIssues)
            {
                job.FailureReason = validation.Summary;
                await SetStatusAsync(job, IngestionJobStatus.NeedsReview, validation.Summary, cancellationToken);
                return;
            }

            var syncResult = await clientRecordSyncService.SyncAsync(db, job, cancellationToken);
            await SetStatusAsync(job, IngestionJobStatus.Synced, syncResult.Message, cancellationToken);

            var quote = await CreateQuoteSubmissionAsync(job, cancellationToken);
            job.QuoteSubmission = quote;
            job.QuoteSubmissionId = quote.Id;

            var hydratedSyncResult = JsonDefaults.Deserialize<SyncResultDto>(job.SyncResultJson)
                ?? new SyncResultDto(null, null, null, null, null, "Synced", "Client record synced.");

            job.SyncResultJson = JsonDefaults.Serialize(hydratedSyncResult with
            {
                QuoteSubmissionId = quote.Id,
                Status = "QuoteGenerated",
                Message = $"Quote draft {quote.SubmissionNumber} is ready for review.",
            });

            await db.SaveChangesAsync(cancellationToken);
            await SetStatusAsync(job, IngestionJobStatus.QuoteGenerated, $"Generated quote draft {quote.SubmissionNumber}.", cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to process ingestion job {JobId}", jobId);
            job.FailureReason = exception.Message;
            await SetStatusAsync(job, IngestionJobStatus.Failed, exception.Message, cancellationToken);
        }
    }

    private async Task<QuoteSubmission> CreateQuoteSubmissionAsync(IngestionJob job, CancellationToken cancellationToken)
    {
        var fields = JsonDefaults.Deserialize<Dictionary<string, string?>>(job.ExtractedFieldsJson)
            ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        var submissionCount = await db.QuoteSubmissions.CountAsync(cancellationToken);
        var quote = new QuoteSubmission
        {
            ClientRecordId = job.ClientRecordId ?? throw new InvalidOperationException("Client record must exist before quote generation."),
            SubmissionNumber = $"Q-{DateTimeOffset.UtcNow:yyyyMMdd}-{submissionCount + 1:000}",
            Status = "Draft",
            InsuredName = GetField(fields, "insuredName"),
            BrokerName = GetField(fields, "brokerName"),
            BrokerEmail = GetField(fields, "brokerEmail"),
            EffectiveDate = GetField(fields, "effectiveDate"),
            BusinessDescription = GetField(fields, "businessDescription"),
            RiskAddress = GetField(fields, "riskAddress"),
            CoverageType = GetField(fields, "coverageType"),
            RequestedLimit = GetField(fields, "requestedLimit"),
            Deductible = GetField(fields, "deductible"),
            PriorLossesDeclared = GetField(fields, "priorLossesDeclared"),
        };

        db.QuoteSubmissions.Add(quote);
        await db.SaveChangesAsync(cancellationToken);
        return quote;
    }

    private async Task SetStatusAsync(
        IngestionJob job,
        IngestionJobStatus status,
        string? notes,
        CancellationToken cancellationToken)
    {
        job.Status = status;
        job.UpdatedAt = DateTimeOffset.UtcNow;
        db.IngestionJobEvents.Add(new IngestionJobEvent
        {
            IngestionJobId = job.Id,
            Status = status,
            Notes = notes,
            OccurredAt = job.UpdatedAt,
        });

        await db.SaveChangesAsync(cancellationToken);
    }

    private static string GetField(IReadOnlyDictionary<string, string?> fields, string key)
    {
        return fields.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : string.Empty;
    }
}
