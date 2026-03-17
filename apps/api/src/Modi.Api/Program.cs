using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Modi.Api.Features.Ingestion;
using Modi.Api.Persistence;
using Modi.Api.Seed;
using Modi.Api.Services;
using Modi.Api.Workers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var postgresConnectionString = builder.Configuration.GetConnectionString("Postgres");
if (string.IsNullOrWhiteSpace(postgresConnectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:Postgres is required. Set it in environment variables, .env, or appsettings.Development.json.");
}

var sqliteConnectionString = builder.Configuration.GetConnectionString("Sqlite");
if (string.IsNullOrWhiteSpace(sqliteConnectionString))
{
    var sqlitePath = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "../../../../.artifacts/modi-dev.db"));
    var sqliteDirectory = Path.GetDirectoryName(sqlitePath);
    if (!string.IsNullOrWhiteSpace(sqliteDirectory))
    {
        Directory.CreateDirectory(sqliteDirectory);
    }

    sqliteConnectionString = $"Data Source={sqlitePath}";
}

var useSqliteFallback = false;
if (builder.Environment.IsDevelopment())
{
    try
    {
        await using var probeConnection = new NpgsqlConnection(postgresConnectionString);
        await probeConnection.OpenAsync();
    }
    catch
    {
        useSqliteFallback = true;
    }
}

builder.Services.Configure<FeatureOptions>(builder.Configuration.GetSection(FeatureOptions.SectionName));
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.SectionName));
builder.Services.AddDbContext<ModiDbContext>(options =>
{
    if (useSqliteFallback)
    {
        options.UseSqlite(sqliteConnectionString);
    }
    else
    {
        options.UseNpgsql(postgresConnectionString);
    }
});
builder.Services.AddSingleton<IIngestionJobQueue, IngestionJobQueue>();
builder.Services.AddScoped<IDocumentStorage, LocalFileDocumentStorage>();
builder.Services.AddScoped<IPdfTextExtractor, PdfPigTextExtractor>();
builder.Services.AddScoped<IDocumentClassifier, DeterministicDocumentClassifier>();
builder.Services.AddScoped<IFieldExtractor, DeterministicFieldExtractor>();
builder.Services.AddScoped<IKnowledgeRetriever, KeywordKnowledgeRetriever>();
builder.Services.AddScoped<IValidationService, RuleBasedValidationService>();
builder.Services.AddScoped<IClientRecordSyncService, DemoClientRecordSyncService>();
builder.Services.AddScoped<IIngestionJobProcessor, IngestionJobProcessor>();
builder.Services.AddHostedService<IngestionWorker>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseHttpsRedirection();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ModiDbContext>();
    var migrations = db.Database.GetMigrations();

    if (migrations.Any())
    {
        await db.Database.MigrateAsync();
    }
    else
    {
        await db.Database.EnsureCreatedAsync();
    }

    await KnowledgeArticleSeeder.SeedAsync(db, CancellationToken.None);
}

app.MapGet("/api/health", () => Results.Ok(new
{
    status = "ok",
    time = DateTimeOffset.UtcNow,
    databaseProvider = useSqliteFallback ? "sqlite" : "postgres",
})).WithName("GetHealth");

app.MapIngestionEndpoints();

app.Run();

public partial class Program;
