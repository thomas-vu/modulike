using Modi.Api.Contracts.Ingestion;
using Modi.Api.Domain;
using Modi.Api.Infrastructure;

namespace Modi.Api.Features.Ingestion;

internal static class IngestionJobMappings
{
    public static IngestionJobSummaryDto ToSummaryDto(IngestionJob job)
    {
        return new IngestionJobSummaryDto(
            Id: job.Id,
            FileName: job.Document.OriginalFileName,
            SubmissionType: job.SubmissionType,
            Status: job.Status.ToString(),
            Classification: job.Classification,
            Confidence: job.OverallConfidence,
            CreatedAt: job.CreatedAt,
            UpdatedAt: job.UpdatedAt);
    }

    public static IngestionJobDetailsDto ToDetailsDto(IngestionJob job)
    {
        var extractedFields = JsonDefaults.Deserialize<Dictionary<string, string?>>(job.ExtractedFieldsJson)
            ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        var validationIssues = JsonDefaults.Deserialize<List<ValidationIssueDto>>(job.ValidationIssuesJson)
            ?? [];

        var syncResult = JsonDefaults.Deserialize<SyncResultDto>(job.SyncResultJson);
        var quoteSubmission = job.QuoteSubmission is null
            ? null
            : new QuoteSubmissionDto(
                Id: job.QuoteSubmission.Id,
                Status: job.QuoteSubmission.Status,
                InsuredName: job.QuoteSubmission.InsuredName,
                BrokerName: job.QuoteSubmission.BrokerName,
                BrokerEmail: job.QuoteSubmission.BrokerEmail,
                EffectiveDate: job.QuoteSubmission.EffectiveDate,
                BusinessDescription: job.QuoteSubmission.BusinessDescription,
                RiskAddress: job.QuoteSubmission.RiskAddress,
                CoverageType: job.QuoteSubmission.CoverageType,
                RequestedLimit: job.QuoteSubmission.RequestedLimit,
                Deductible: job.QuoteSubmission.Deductible,
                PriorLossesDeclared: job.QuoteSubmission.PriorLossesDeclared);

        return new IngestionJobDetailsDto(
            Id: job.Id,
            FileName: job.Document.OriginalFileName,
            SubmissionType: job.SubmissionType,
            Status: job.Status.ToString(),
            Classification: job.Classification,
            Confidence: job.OverallConfidence,
            CreatedAt: job.CreatedAt,
            UpdatedAt: job.UpdatedAt,
            Stages: BuildStages(job),
            ExtractedFields: extractedFields,
            ValidationIssues: validationIssues,
            SyncResult: syncResult,
            QuoteSubmission: quoteSubmission,
            ProcessingMessage: job.FailureReason ?? job.ClassificationReasoning,
            SourceTextPreview: BuildSourceTextPreview(job.ExtractedText));
    }

    private static IReadOnlyList<StageStatusDto> BuildStages(IngestionJob job)
    {
        var uploadedEvent = FindEvent(job, IngestionJobStatus.Uploaded);
        var classifiedEvent = FindEvent(job, IngestionJobStatus.Classified);
        var extractedEvent = FindEvent(job, IngestionJobStatus.Extracted);
        var validatedEvent = FindEvent(job, IngestionJobStatus.Validated);
        var syncedEvent = FindEvent(job, IngestionJobStatus.Synced);
        var automatedEvent = FindEvent(job, IngestionJobStatus.QuoteGenerated);
        var needsReviewEvent = FindEvent(job, IngestionJobStatus.NeedsReview);
        var unsupportedEvent = FindEvent(job, IngestionJobStatus.Unsupported);
        var failedEvent = FindEvent(job, IngestionJobStatus.Failed);

        return
        [
            new StageStatusDto(
                Name: "Intake",
                Status: uploadedEvent is null ? "pending" : "complete",
                StartedAt: uploadedEvent?.OccurredAt,
                CompletedAt: uploadedEvent?.OccurredAt,
                Message: uploadedEvent?.Notes ?? "PDF received and stored."),
            new StageStatusDto(
                Name: "Classify",
                Status: GetClassifyState(job, classifiedEvent, unsupportedEvent, failedEvent),
                StartedAt: classifiedEvent?.OccurredAt ?? uploadedEvent?.OccurredAt,
                CompletedAt: classifiedEvent?.OccurredAt ?? unsupportedEvent?.OccurredAt,
                Message: unsupportedEvent?.Notes ?? classifiedEvent?.Notes ?? "Identify the document type."),
            new StageStatusDto(
                Name: "Extract",
                Status: GetExtractState(job, extractedEvent, failedEvent),
                StartedAt: extractedEvent?.OccurredAt ?? classifiedEvent?.OccurredAt,
                CompletedAt: extractedEvent?.OccurredAt,
                Message: extractedEvent?.Notes ?? "Pull canonical quote fields from the PDF."),
            new StageStatusDto(
                Name: "Validate",
                Status: GetValidateState(job, validatedEvent, needsReviewEvent, failedEvent),
                StartedAt: validatedEvent?.OccurredAt ?? extractedEvent?.OccurredAt,
                CompletedAt: validatedEvent?.OccurredAt,
                Message: needsReviewEvent?.Notes ?? validatedEvent?.Notes ?? "Apply confidence and business rules."),
            new StageStatusDto(
                Name: "Sync",
                Status: GetSyncState(job, syncedEvent, failedEvent),
                StartedAt: syncedEvent?.OccurredAt ?? validatedEvent?.OccurredAt,
                CompletedAt: syncedEvent?.OccurredAt,
                Message: syncedEvent?.Notes ?? "Attach the document and create an activity."),
            new StageStatusDto(
                Name: "Automate",
                Status: GetAutomateState(job, automatedEvent, failedEvent),
                StartedAt: automatedEvent?.OccurredAt ?? syncedEvent?.OccurredAt,
                CompletedAt: automatedEvent?.OccurredAt,
                Message: automatedEvent?.Notes ?? "Generate the quote draft."),
        ];
    }

    private static string GetClassifyState(
        IngestionJob job,
        IngestionJobEvent? classifiedEvent,
        IngestionJobEvent? unsupportedEvent,
        IngestionJobEvent? failedEvent)
    {
        if (unsupportedEvent is not null)
        {
            return "failed";
        }

        if (classifiedEvent is not null)
        {
            return "complete";
        }

        if (job.Status == IngestionJobStatus.Uploaded)
        {
            return "running";
        }

        if (failedEvent is not null)
        {
            return "failed";
        }

        return "pending";
    }

    private static string GetExtractState(IngestionJob job, IngestionJobEvent? extractedEvent, IngestionJobEvent? failedEvent)
    {
        if (extractedEvent is not null)
        {
            return "complete";
        }

        if (job.Status == IngestionJobStatus.Classified)
        {
            return "running";
        }

        if (job.Status == IngestionJobStatus.Unsupported)
        {
            return "blocked";
        }

        if (failedEvent is not null && job.Classification is not null)
        {
            return "failed";
        }

        return "pending";
    }

    private static string GetValidateState(
        IngestionJob job,
        IngestionJobEvent? validatedEvent,
        IngestionJobEvent? needsReviewEvent,
        IngestionJobEvent? failedEvent)
    {
        if (needsReviewEvent is not null)
        {
            return "blocked";
        }

        if (validatedEvent is not null)
        {
            return "complete";
        }

        if (job.Status == IngestionJobStatus.Extracted)
        {
            return "running";
        }

        if (failedEvent is not null && job.Events.Any(jobEvent => jobEvent.Status == IngestionJobStatus.Extracted))
        {
            return "failed";
        }

        return "pending";
    }

    private static string GetSyncState(IngestionJob job, IngestionJobEvent? syncedEvent, IngestionJobEvent? failedEvent)
    {
        if (syncedEvent is not null)
        {
            return "complete";
        }

        if (job.Status == IngestionJobStatus.Validated)
        {
            return "running";
        }

        if (job.Status is IngestionJobStatus.NeedsReview or IngestionJobStatus.Unsupported)
        {
            return "pending";
        }

        if (failedEvent is not null && job.Events.Any(jobEvent => jobEvent.Status == IngestionJobStatus.Validated))
        {
            return "failed";
        }

        return "pending";
    }

    private static string GetAutomateState(IngestionJob job, IngestionJobEvent? automatedEvent, IngestionJobEvent? failedEvent)
    {
        if (automatedEvent is not null)
        {
            return "complete";
        }

        if (job.Status == IngestionJobStatus.Synced)
        {
            return "running";
        }

        if (job.Status is IngestionJobStatus.NeedsReview or IngestionJobStatus.Unsupported)
        {
            return "pending";
        }

        if (failedEvent is not null && job.Events.Any(jobEvent => jobEvent.Status == IngestionJobStatus.Synced))
        {
            return "failed";
        }

        return "pending";
    }

    private static IngestionJobEvent? FindEvent(IngestionJob job, IngestionJobStatus status)
    {
        return job.Events
            .Where(jobEvent => jobEvent.Status == status)
            .OrderByDescending(jobEvent => jobEvent.OccurredAt)
            .FirstOrDefault();
    }

    private static string? BuildSourceTextPreview(string? extractedText)
    {
        if (string.IsNullOrWhiteSpace(extractedText))
        {
            return null;
        }

        return extractedText.Length <= 700
            ? extractedText
            : $"{extractedText[..700]}...";
    }
}
