using Microsoft.EntityFrameworkCore;
using Modi.Api.Domain;

namespace Modi.Api.Persistence;

public sealed class ModiDbContext(DbContextOptions<ModiDbContext> options) : DbContext(options)
{
    public DbSet<ActivityRecord> Activities => Set<ActivityRecord>();

    public DbSet<ClientRecord> ClientRecords => Set<ClientRecord>();

    public DbSet<DocumentAsset> Documents => Set<DocumentAsset>();

    public DbSet<IngestionJob> IngestionJobs => Set<IngestionJob>();

    public DbSet<IngestionJobEvent> IngestionJobEvents => Set<IngestionJobEvent>();

    public DbSet<KnowledgeArticle> KnowledgeArticles => Set<KnowledgeArticle>();

    public DbSet<QuoteSubmission> QuoteSubmissions => Set<QuoteSubmission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DocumentAsset>(entity =>
        {
            entity.ToTable("documents");
            entity.HasKey(document => document.Id);
            entity.Property(document => document.Purpose).HasConversion<string>();
            entity.Property(document => document.OriginalFileName).HasMaxLength(260);
            entity.Property(document => document.StoredFileName).HasMaxLength(260);
            entity.Property(document => document.StoragePath).HasMaxLength(1024);
            entity.Property(document => document.ContentType).HasMaxLength(128);
        });

        modelBuilder.Entity<IngestionJob>(entity =>
        {
            entity.ToTable("ingestion_jobs");
            entity.HasKey(job => job.Id);
            entity.Property(job => job.SubmissionType).HasMaxLength(32);
            entity.Property(job => job.Status).HasConversion<string>();
            entity.Property(job => job.Classification).HasMaxLength(128);
            entity.Property(job => job.ClassificationReasoning).HasMaxLength(1024);
            entity.Property(job => job.ExtractedText).HasColumnType("text");
            entity.Property(job => job.ExtractedFieldsJson).HasColumnType("jsonb");
            entity.Property(job => job.ValidationIssuesJson).HasColumnType("jsonb");
            entity.Property(job => job.KnowledgeMatchesJson).HasColumnType("jsonb");
            entity.Property(job => job.SyncResultJson).HasColumnType("jsonb");
            entity.Property(job => job.FailureReason).HasMaxLength(1024);
            entity.HasOne(job => job.Document)
                .WithMany(document => document.IngestionJobs)
                .HasForeignKey(job => job.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(job => job.ClientRecord)
                .WithMany()
                .HasForeignKey(job => job.ClientRecordId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(job => job.Activity)
                .WithMany()
                .HasForeignKey(job => job.ActivityId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(job => job.QuoteSubmission)
                .WithMany()
                .HasForeignKey(job => job.QuoteSubmissionId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<IngestionJobEvent>(entity =>
        {
            entity.ToTable("ingestion_job_events");
            entity.HasKey(jobEvent => jobEvent.Id);
            entity.Property(jobEvent => jobEvent.Status).HasConversion<string>();
            entity.Property(jobEvent => jobEvent.Notes).HasMaxLength(1024);
            entity.HasOne(jobEvent => jobEvent.IngestionJob)
                .WithMany(job => job.Events)
                .HasForeignKey(jobEvent => jobEvent.IngestionJobId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ClientRecord>(entity =>
        {
            entity.ToTable("client_records");
            entity.HasKey(client => client.Id);
            entity.HasIndex(client => client.ClientNumber).IsUnique();
            entity.Property(client => client.ClientNumber).HasMaxLength(64);
            entity.Property(client => client.InsuredName).HasMaxLength(256);
            entity.Property(client => client.BrokerName).HasMaxLength(256);
            entity.Property(client => client.BrokerEmail).HasMaxLength(256);
            entity.Property(client => client.RiskAddress).HasMaxLength(512);
            entity.Property(client => client.BusinessDescription).HasColumnType("text");
            entity.Property(client => client.CoverageType).HasMaxLength(128);
        });

        modelBuilder.Entity<ActivityRecord>(entity =>
        {
            entity.ToTable("activities");
            entity.HasKey(activity => activity.Id);
            entity.Property(activity => activity.ActivityType).HasMaxLength(128);
            entity.Property(activity => activity.Summary).HasMaxLength(1024);
            entity.HasOne(activity => activity.ClientRecord)
                .WithMany(client => client.Activities)
                .HasForeignKey(activity => activity.ClientRecordId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(activity => activity.Document)
                .WithMany()
                .HasForeignKey(activity => activity.DocumentId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<QuoteSubmission>(entity =>
        {
            entity.ToTable("quote_submissions");
            entity.HasKey(quote => quote.Id);
            entity.HasIndex(quote => quote.SubmissionNumber).IsUnique();
            entity.Property(quote => quote.SubmissionNumber).HasMaxLength(64);
            entity.Property(quote => quote.Status).HasMaxLength(64);
            entity.Property(quote => quote.InsuredName).HasMaxLength(256);
            entity.Property(quote => quote.BrokerName).HasMaxLength(256);
            entity.Property(quote => quote.BrokerEmail).HasMaxLength(256);
            entity.Property(quote => quote.EffectiveDate).HasMaxLength(64);
            entity.Property(quote => quote.BusinessDescription).HasColumnType("text");
            entity.Property(quote => quote.RiskAddress).HasMaxLength(512);
            entity.Property(quote => quote.CoverageType).HasMaxLength(128);
            entity.Property(quote => quote.RequestedLimit).HasMaxLength(64);
            entity.Property(quote => quote.Deductible).HasMaxLength(64);
            entity.Property(quote => quote.PriorLossesDeclared).HasMaxLength(64);
            entity.HasOne(quote => quote.ClientRecord)
                .WithMany(client => client.QuoteSubmissions)
                .HasForeignKey(quote => quote.ClientRecordId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<KnowledgeArticle>(entity =>
        {
            entity.ToTable("knowledge_articles");
            entity.HasKey(article => article.Id);
            entity.Property(article => article.Title).HasMaxLength(256);
            entity.Property(article => article.TagsCsv).HasMaxLength(512);
            entity.Property(article => article.AppliesTo).HasMaxLength(64);
            entity.Property(article => article.Content).HasColumnType("text");
        });
    }
}
