namespace Modi.Api.Services;

internal sealed class DeterministicDocumentClassifier : IDocumentClassifier
{
    private static readonly string[] QuoteSignals =
    [
        "quote",
        "submission",
        "insured",
        "broker",
        "coverage",
        "effective date",
        "requested limit",
        "risk address",
    ];

    public Task<ClassificationResult> ClassifyAsync(string fileName, string extractedText, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var haystack = $"{fileName} {extractedText}".ToLowerInvariant();
        var matchedSignals = QuoteSignals.Where(haystack.Contains).ToArray();

        if (matchedSignals.Length >= 4)
        {
            var confidence = Math.Min(0.99d, 0.52d + (matchedSignals.Length * 0.06d));
            return Task.FromResult(new ClassificationResult(
                DocumentType: "QuoteSubmission",
                Confidence: confidence,
                Reasoning: $"Matched quote signals: {string.Join(", ", matchedSignals)}."));
        }

        return Task.FromResult(new ClassificationResult(
            DocumentType: "Unsupported",
            Confidence: 0.35d,
            Reasoning: "Document did not contain enough quote submission signals for automated processing."));
    }
}
