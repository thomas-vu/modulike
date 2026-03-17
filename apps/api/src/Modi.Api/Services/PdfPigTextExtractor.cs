using UglyToad.PdfPig;

namespace Modi.Api.Services;

internal sealed class PdfPigTextExtractor(IDocumentStorage documentStorage) : IPdfTextExtractor
{
    public async Task<string> ExtractTextAsync(string storagePath, CancellationToken cancellationToken)
    {
        await using var stream = await documentStorage.OpenReadAsync(storagePath, cancellationToken);
        using var document = PdfDocument.Open(stream);

        var pages = document.GetPages()
            .Select(page => page.Text)
            .Where(text => !string.IsNullOrWhiteSpace(text));

        return string.Join(Environment.NewLine + Environment.NewLine, pages).Trim();
    }
}
