using System.Globalization;
using System.Text.RegularExpressions;

namespace Modi.Api.Services;

internal sealed partial class DeterministicFieldExtractor : IFieldExtractor
{
    private const string NextLabelPattern =
        @"(?:insured(?: name)?|applicant|broker(?: name)?|broker email|effective date|business description|risk address|coverage type|requested limit|limit|deductible|prior losses(?: declared)?)\s*:";

    private static readonly string[] OrderedFields =
    [
        "insuredName",
        "brokerName",
        "brokerEmail",
        "effectiveDate",
        "businessDescription",
        "riskAddress",
        "coverageType",
        "requestedLimit",
        "deductible",
        "priorLossesDeclared",
    ];

    public Task<ExtractionResult> ExtractAsync(string fileName, string extractedText, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedText = extractedText.Replace("\r\n", "\n");
        var fields = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["insuredName"] = MatchValue(normalizedText, "insured(?: name)?", "applicant"),
            ["brokerName"] = MatchValue(normalizedText, "broker(?: name)?"),
            ["brokerEmail"] = MatchValue(normalizedText, "broker email", "email"),
            ["effectiveDate"] = NormalizeDate(MatchValue(normalizedText, "effective date")),
            ["businessDescription"] = MatchParagraph(normalizedText, "business description"),
            ["riskAddress"] = MatchValue(normalizedText, "risk address"),
            ["coverageType"] = MatchValue(normalizedText, "coverage type"),
            ["requestedLimit"] = NormalizeCurrency(MatchValue(normalizedText, "requested limit", "limit")),
            ["deductible"] = NormalizeCurrency(MatchValue(normalizedText, "deductible")),
            ["priorLossesDeclared"] = NormalizeBoolean(MatchValue(normalizedText, "prior losses(?: declared)?")),
        };

        var populatedCount = OrderedFields.Count(field => !string.IsNullOrWhiteSpace(fields[field]));
        var confidence = populatedCount == 0
            ? 0.25d
            : Math.Min(0.98d, 0.35d + (populatedCount * 0.06d));

        return Task.FromResult(new ExtractionResult(
            Fields: fields,
            Confidence: confidence,
            Summary: $"Matched {populatedCount} of {OrderedFields.Length} canonical quote fields."));
    }

    private static string? MatchValue(string text, params string[] labels)
    {
        foreach (var label in labels)
        {
            var regex = new Regex($@"(?im)^\s*(?:{label})\s*:\s*(.+?)\s*$");
            var match = regex.Match(text);
            if (match.Success)
            {
                return match.Groups[1].Value.Trim();
            }

            var inlineRegex = new Regex(
                $@"(?is)(?:{label})\s*:\s*(.+?)(?=\s*{NextLabelPattern}|\s*$)");
            var inlineMatch = inlineRegex.Match(text);
            if (inlineMatch.Success)
            {
                return CollapseWhitespace(inlineMatch.Groups[1].Value);
            }
        }

        return null;
    }

    private static string? MatchParagraph(string text, string label)
    {
        var regex = new Regex(
            $@"(?ims)^\s*(?:{label})\s*:\s*(.+?)(?:\n\s*[A-Za-z][A-Za-z ]+\s*:|\z)");

        var match = regex.Match(text);
        if (match.Success)
        {
            return CollapseWhitespace(match.Groups[1].Value);
        }

        var inlineRegex = new Regex(
            $@"(?is)(?:{label})\s*:\s*(.+?)(?=\s*{NextLabelPattern}|\s*$)");
        var inlineMatch = inlineRegex.Match(text);
        return inlineMatch.Success ? CollapseWhitespace(inlineMatch.Groups[1].Value) : null;
    }

    private static string? NormalizeDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsed))
        {
            return parsed.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return value.Trim();
    }

    private static string? NormalizeCurrency(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var cleaned = CurrencyNoiseRegex().Replace(value, string.Empty);
        if (decimal.TryParse(cleaned, NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed.ToString("0.##", CultureInfo.InvariantCulture);
        }

        return value.Trim();
    }

    private static string? NormalizeBoolean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim().ToLowerInvariant() switch
        {
            "yes" or "y" or "true" => "Yes",
            "no" or "n" or "false" => "No",
            _ => value.Trim(),
        };
    }

    private static string CollapseWhitespace(string value)
    {
        return WhitespaceRegex().Replace(value.Trim(), " ");
    }

    [GeneratedRegex(@"[$,]")]
    private static partial Regex CurrencyNoiseRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
