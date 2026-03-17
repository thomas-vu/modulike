using Microsoft.Extensions.Options;

namespace Modi.Api.Services;

internal sealed class LocalFileDocumentStorage(
    IHostEnvironment environment,
    IOptions<StorageOptions> storageOptions) : IDocumentStorage
{
    private readonly string _rootPath = ResolveRootPath(environment.ContentRootPath, storageOptions.Value.RootPath);

    public async Task<StoredDocument> SaveUploadAsync(
        Stream stream,
        string fileName,
        string? contentType,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_rootPath);

        var extension = Path.GetExtension(fileName);
        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var storagePath = Path.Combine(_rootPath, storedFileName);

        await using var fileStream = File.Create(storagePath);
        await stream.CopyToAsync(fileStream, cancellationToken);

        return new StoredDocument(
            OriginalFileName: Path.GetFileName(fileName),
            StoredFileName: storedFileName,
            StoragePath: storagePath,
            ContentType: string.IsNullOrWhiteSpace(contentType) ? "application/pdf" : contentType,
            SizeBytes: fileStream.Length);
    }

    public Task<Stream> OpenReadAsync(string storagePath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Stream stream = File.OpenRead(storagePath);
        return Task.FromResult(stream);
    }

    private static string ResolveRootPath(string contentRootPath, string configuredRootPath)
    {
        if (Path.IsPathRooted(configuredRootPath))
        {
            return configuredRootPath;
        }

        return Path.GetFullPath(Path.Combine(contentRootPath, configuredRootPath));
    }
}
