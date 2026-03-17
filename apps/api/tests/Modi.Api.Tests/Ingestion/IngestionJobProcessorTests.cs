using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Modi.Api.Domain;
using Modi.Api.Persistence;
using Modi.Api.Seed;
using Modi.Api.Services;

namespace Modi.Api.Tests.Ingestion;

public sealed class IngestionJobProcessorTests : IDisposable
{
    private readonly string _databaseName = Guid.NewGuid().ToString("N");
    private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"modi-tests-{Guid.NewGuid():N}");

    public IngestionJobProcessorTests()
    {
        Directory.CreateDirectory(_tempDirectory);
    }

    [Fact]
    public async Task ProcessAsync_CompletesHappyPathQuoteWorkflow()
    {
        Guid jobId;

        await using (var seedDb = CreateDbContext())
        {
            await KnowledgeArticleSeeder.SeedAsync(seedDb, CancellationToken.None);
            jobId = await CreateJobAsync(
                seedDb,
                "complete-quote.pdf",
                """
                Quote Submission
                Insured Name: Acme Manufacturing Ltd
                Broker Name: Riley Broker
                Broker Email: riley@example.com
                Effective Date: 2026-04-01
                Business Description: Custom metal fabrication
                Risk Address: 100 Industrial Way, Edmonton, AB
                Coverage Type: General Liability
                Requested Limit: $1000000
                Deductible: $5000
                Prior Losses Declared: No
                """);
        }

        await using (var processingDb = CreateDbContext())
        {
            var processor = CreateProcessor(processingDb);
            await processor.ProcessAsync(jobId, CancellationToken.None);
        }

        await using var assertionDb = CreateDbContext();
        var processedJob = await assertionDb.IngestionJobs
            .Include(job => job.QuoteSubmission)
            .Include(job => job.Events)
            .FirstAsync(job => job.Id == jobId);

        Assert.Equal(IngestionJobStatus.QuoteGenerated, processedJob.Status);
        Assert.NotNull(processedJob.ClientRecordId);
        Assert.NotNull(processedJob.ActivityId);
        Assert.NotNull(processedJob.QuoteSubmissionId);
        Assert.NotNull(processedJob.SyncResultJson);
        Assert.NotNull(processedJob.QuoteSubmission);
        Assert.Equal(1, await assertionDb.ClientRecords.CountAsync());
        Assert.Equal(1, await assertionDb.Activities.CountAsync());
        Assert.Equal(1, await assertionDb.QuoteSubmissions.CountAsync());
    }

    [Fact]
    public async Task ProcessAsync_MarksIncompleteQuotesForReview()
    {
        Guid jobId;

        await using (var seedDb = CreateDbContext())
        {
            await KnowledgeArticleSeeder.SeedAsync(seedDb, CancellationToken.None);
            jobId = await CreateJobAsync(
                seedDb,
                "incomplete-quote.pdf",
                """
                Quote Submission
                Insured Name: Northwind Transport
                Broker Name: Riley Broker
                Broker Email: riley@example.com
                Business Description: Refrigerated trucking
                Coverage Type: Cargo
                Prior Losses Declared: Yes
                """);
        }

        await using (var processingDb = CreateDbContext())
        {
            var processor = CreateProcessor(processingDb);
            await processor.ProcessAsync(jobId, CancellationToken.None);
        }

        await using var assertionDb = CreateDbContext();
        var processedJob = await assertionDb.IngestionJobs
            .Include(job => job.Events)
            .FirstAsync(job => job.Id == jobId);

        Assert.Equal(IngestionJobStatus.NeedsReview, processedJob.Status);
        Assert.Null(processedJob.ClientRecordId);
        Assert.Null(processedJob.ActivityId);
        Assert.Null(processedJob.QuoteSubmissionId);
        Assert.Contains("blocking issues", processedJob.FailureReason, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, await assertionDb.ClientRecords.CountAsync());
        Assert.Equal(0, await assertionDb.QuoteSubmissions.CountAsync());
    }

    [Fact]
    public async Task ProcessAsync_FlagsUnsupportedDocuments()
    {
        Guid jobId;

        await using (var seedDb = CreateDbContext())
        {
            await KnowledgeArticleSeeder.SeedAsync(seedDb, CancellationToken.None);
            jobId = await CreateJobAsync(
                seedDb,
                "invoice.pdf",
                """
                Accounts Payable Invoice
                Vendor: Stationery Hub
                Total Due: $413.22
                Invoice Date: 2026-03-17
                """);
        }

        await using (var processingDb = CreateDbContext())
        {
            var processor = CreateProcessor(processingDb);
            await processor.ProcessAsync(jobId, CancellationToken.None);
        }

        await using var assertionDb = CreateDbContext();
        var processedJob = await assertionDb.IngestionJobs
            .Include(job => job.Events)
            .FirstAsync(job => job.Id == jobId);

        Assert.Equal(IngestionJobStatus.Unsupported, processedJob.Status);
        Assert.Equal("Unsupported", processedJob.Classification);
        Assert.Null(processedJob.ClientRecordId);
        Assert.Null(processedJob.QuoteSubmissionId);
        Assert.Equal(0, await assertionDb.ClientRecords.CountAsync());
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private ModiDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ModiDbContext>()
            .UseInMemoryDatabase(databaseName: _databaseName)
            .Options;

        return new ModiDbContext(options);
    }

    private IngestionJobProcessor CreateProcessor(ModiDbContext db)
    {
        var storage = new TestDocumentStorage();
        return new IngestionJobProcessor(
            db,
            NullLogger<IngestionJobProcessor>.Instance,
            new PdfPigTextExtractor(storage),
            new DeterministicDocumentClassifier(),
            new DeterministicFieldExtractor(),
            new KeywordKnowledgeRetriever(db),
            new RuleBasedValidationService(),
            new DemoClientRecordSyncService());
    }

    private async Task<Guid> CreateJobAsync(ModiDbContext db, string fileName, string content)
    {
        var documentPath = Path.Combine(_tempDirectory, fileName);
        await File.WriteAllBytesAsync(documentPath, BuildPdf(content));

        var document = new DocumentAsset
        {
            OriginalFileName = fileName,
            StoredFileName = fileName,
            StoragePath = documentPath,
            ContentType = "application/pdf",
            SizeBytes = new FileInfo(documentPath).Length,
            Purpose = DocumentPurpose.Upload,
        };

        var job = new IngestionJob
        {
            Document = document,
            SubmissionType = "quote",
            Status = IngestionJobStatus.Uploaded,
            OverallConfidence = 0.25d,
        };

        job.Events.Add(new IngestionJobEvent
        {
            IngestionJob = job,
            Status = IngestionJobStatus.Uploaded,
            Notes = "Stored the uploaded PDF and queued it for processing.",
            OccurredAt = DateTimeOffset.UtcNow,
        });

        db.IngestionJobs.Add(job);
        await db.SaveChangesAsync();
        return job.Id;
    }

    private static byte[] BuildPdf(string content)
    {
        var lines = content.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var streamBuilder = new StringBuilder();
        streamBuilder.AppendLine("BT");
        streamBuilder.AppendLine("/F1 12 Tf");
        streamBuilder.AppendLine("72 720 Td");

        for (var index = 0; index < lines.Length; index++)
        {
            if (index > 0)
            {
                streamBuilder.AppendLine("0 -16 Td");
            }

            streamBuilder.Append('(')
                .Append(EscapePdfString(lines[index]))
                .AppendLine(") Tj");
        }

        streamBuilder.AppendLine("ET");
        var stream = streamBuilder.ToString();

        var objects = new[]
        {
            "1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n",
            "2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n",
            "3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>\nendobj\n",
            $"4 0 obj\n<< /Length {Encoding.ASCII.GetByteCount(stream)} >>\nstream\n{stream}endstream\nendobj\n",
            "5 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n",
        };

        var pdfBuilder = new StringBuilder();
        pdfBuilder.Append("%PDF-1.4\n");

        var offsets = new List<int> { 0 };
        foreach (var pdfObject in objects)
        {
            offsets.Add(Encoding.ASCII.GetByteCount(pdfBuilder.ToString()));
            pdfBuilder.Append(pdfObject);
        }

        var xrefOffset = Encoding.ASCII.GetByteCount(pdfBuilder.ToString());
        pdfBuilder.Append($"xref\n0 {objects.Length + 1}\n");
        pdfBuilder.Append("0000000000 65535 f \n");

        foreach (var offset in offsets.Skip(1))
        {
            pdfBuilder.Append(offset.ToString("D10"))
                .Append(" 00000 n \n");
        }

        pdfBuilder.Append("trailer\n")
            .Append($"<< /Root 1 0 R /Size {objects.Length + 1} >>\n")
            .Append("startxref\n")
            .Append(xrefOffset)
            .Append("\n%%EOF");

        return Encoding.ASCII.GetBytes(pdfBuilder.ToString());
    }

    private static string EscapePdfString(string value)
    {
        return value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("(", "\\(", StringComparison.Ordinal)
            .Replace(")", "\\)", StringComparison.Ordinal);
    }

    private sealed class TestDocumentStorage : IDocumentStorage
    {
        public Task<StoredDocument> SaveUploadAsync(Stream stream, string fileName, string? contentType, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<Stream> OpenReadAsync(string storagePath, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Stream stream = File.OpenRead(storagePath);
            return Task.FromResult(stream);
        }
    }
}
