using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Modi.Api.Contracts.Ingestion;
using Modi.Api.Domain;
using Modi.Api.Persistence;
using Modi.Api.Services;
using Modi.Api.Workers;

namespace Modi.Api.Features.Ingestion;

internal static class IngestionEndpoints
{
    private static readonly HashSet<IngestionJobStatus> RetryableStatuses =
    [
        IngestionJobStatus.NeedsReview,
        IngestionJobStatus.Failed,
        IngestionJobStatus.Unsupported,
    ];

    public static IEndpointRouteBuilder MapIngestionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/ingestion/jobs").WithTags("Ingestion");

        group.MapGet("/", GetJobsAsync)
            .WithName("ListIngestionJobs")
            .WithOpenApi();

        group.MapGet("/{jobId:guid}", GetJobByIdAsync)
            .WithName("GetIngestionJob")
            .WithOpenApi();

        group.MapPost("/", CreateJobAsync)
            .Accepts<CreateIngestionJobForm>("multipart/form-data")
            .DisableAntiforgery()
            .WithName("CreateIngestionJob")
            .WithOpenApi();

        group.MapPost("/{jobId:guid}/retry", RetryJobAsync)
            .WithName("RetryIngestionJob")
            .WithOpenApi();

        return endpoints;
    }

    private static async Task<IResult> CreateJobAsync(
        [FromForm] CreateIngestionJobForm form,
        ModiDbContext db,
        IDocumentStorage documentStorage,
        IIngestionJobQueue ingestionJobQueue,
        CancellationToken cancellationToken)
    {
        if (form.File is null || form.File.Length == 0)
        {
            return Results.BadRequest(new { message = "A PDF file is required." });
        }

        var submissionType = string.IsNullOrWhiteSpace(form.SubmissionType)
            ? "quote"
            : form.SubmissionType.Trim().ToLowerInvariant();

        if (!string.Equals(submissionType, "quote", StringComparison.Ordinal))
        {
            return Results.BadRequest(new { message = "Only quote submissions are supported in this MVP." });
        }

        var extension = Path.GetExtension(form.File.FileName);
        if (!string.Equals(extension, ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return Results.BadRequest(new { message = "Only PDF uploads are supported for this demo." });
        }

        await using var fileStream = form.File.OpenReadStream();
        var storedDocument = await documentStorage.SaveUploadAsync(
            fileStream,
            form.File.FileName,
            form.File.ContentType,
            cancellationToken);

        var document = new DocumentAsset
        {
            OriginalFileName = storedDocument.OriginalFileName,
            StoredFileName = storedDocument.StoredFileName,
            StoragePath = storedDocument.StoragePath,
            ContentType = storedDocument.ContentType,
            SizeBytes = storedDocument.SizeBytes,
            Purpose = DocumentPurpose.Upload,
        };

        var job = new IngestionJob
        {
            Document = document,
            SubmissionType = submissionType,
            Status = IngestionJobStatus.Uploaded,
            OverallConfidence = 0.25d,
        };

        job.Events.Add(new IngestionJobEvent
        {
            IngestionJob = job,
            Status = IngestionJobStatus.Uploaded,
            Notes = "Stored the uploaded PDF and queued it for processing.",
            OccurredAt = job.CreatedAt,
        });

        db.IngestionJobs.Add(job);
        await db.SaveChangesAsync(cancellationToken);
        await ingestionJobQueue.QueueAsync(job.Id, cancellationToken);

        return Results.Ok(IngestionJobMappings.ToSummaryDto(job));
    }

    private static async Task<IResult> GetJobsAsync(ModiDbContext db, CancellationToken cancellationToken)
    {
        var jobs = await db.IngestionJobs
            .AsNoTracking()
            .Include(job => job.Document)
            .OrderByDescending(job => job.CreatedAt)
            .Take(25)
            .ToListAsync(cancellationToken);

        return Results.Ok(jobs.Select(IngestionJobMappings.ToSummaryDto));
    }

    private static async Task<IResult> GetJobByIdAsync(Guid jobId, ModiDbContext db, CancellationToken cancellationToken)
    {
        var job = await db.IngestionJobs
            .AsNoTracking()
            .Include(candidate => candidate.Document)
            .Include(candidate => candidate.Events)
            .Include(candidate => candidate.QuoteSubmission)
            .FirstOrDefaultAsync(candidate => candidate.Id == jobId, cancellationToken);

        return job is null
            ? Results.NotFound(new { message = $"Ingestion job {jobId} was not found." })
            : Results.Ok(IngestionJobMappings.ToDetailsDto(job));
    }

    private static async Task<IResult> RetryJobAsync(
        Guid jobId,
        ModiDbContext db,
        IIngestionJobQueue ingestionJobQueue,
        CancellationToken cancellationToken)
    {
        var job = await db.IngestionJobs
            .Include(candidate => candidate.Document)
            .Include(candidate => candidate.Events)
            .FirstOrDefaultAsync(candidate => candidate.Id == jobId, cancellationToken);

        if (job is null)
        {
            return Results.NotFound(new { message = $"Ingestion job {jobId} was not found." });
        }

        if (!RetryableStatuses.Contains(job.Status))
        {
            return Results.BadRequest(new { message = $"Only {string.Join(", ", RetryableStatuses)} jobs can be retried." });
        }

        job.Status = IngestionJobStatus.Uploaded;
        job.Classification = null;
        job.ClassificationConfidence = null;
        job.ClassificationReasoning = null;
        job.OverallConfidence = 0.25d;
        job.ExtractedText = null;
        job.ExtractedFieldsJson = null;
        job.ValidationIssuesJson = null;
        job.KnowledgeMatchesJson = null;
        job.SyncResultJson = null;
        job.FailureReason = null;
        job.ClientRecordId = null;
        job.ActivityId = null;
        job.QuoteSubmissionId = null;
        job.UpdatedAt = DateTimeOffset.UtcNow;
        job.Events.Add(new IngestionJobEvent
        {
            IngestionJobId = job.Id,
            Status = IngestionJobStatus.Uploaded,
            Notes = "Retry queued for deterministic reprocessing.",
            OccurredAt = job.UpdatedAt,
        });

        await db.SaveChangesAsync(cancellationToken);
        await ingestionJobQueue.QueueAsync(job.Id, cancellationToken);

        return Results.Ok(IngestionJobMappings.ToSummaryDto(job));
    }
}
