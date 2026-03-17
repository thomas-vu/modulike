using Microsoft.AspNetCore.Http;

namespace Modi.Api.Contracts.Ingestion;

public sealed class CreateIngestionJobForm
{
    public IFormFile? File { get; init; }

    public string? SubmissionType { get; init; }
}
