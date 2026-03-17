using System.Globalization;
using Modi.Api.Contracts.Ingestion;

namespace Modi.Api.Services;

internal sealed class RuleBasedValidationService : IValidationService
{
    private static readonly string[] RequiredFields =
    [
        "insuredName",
        "brokerEmail",
        "effectiveDate",
        "riskAddress",
        "coverageType",
        "requestedLimit",
    ];

    public Task<ValidationResult> ValidateAsync(
        IReadOnlyDictionary<string, string?> fields,
        IReadOnlyCollection<KnowledgeArticleMatch> articles,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var issues = new List<ValidationIssueDto>();
        decimal requestedLimitValue = 0m;

        foreach (var field in RequiredFields)
        {
            if (!fields.TryGetValue(field, out var value) || string.IsNullOrWhiteSpace(value))
            {
                issues.Add(new ValidationIssueDto(
                    Field: field,
                    Severity: "blocking",
                    Message: $"The {field} field is required before a quote draft can be generated.",
                    Confidence: 0.98d));
            }
        }

        if (fields.TryGetValue("brokerEmail", out var brokerEmail)
            && !string.IsNullOrWhiteSpace(brokerEmail)
            && !brokerEmail.Contains('@', StringComparison.Ordinal))
        {
            issues.Add(new ValidationIssueDto(
                Field: "brokerEmail",
                Severity: "blocking",
                Message: "Broker email must be a valid email address.",
                Confidence: 0.9d));
        }

        if (fields.TryGetValue("effectiveDate", out var effectiveDate)
            && !string.IsNullOrWhiteSpace(effectiveDate)
            && !DateTime.TryParse(effectiveDate, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out _))
        {
            issues.Add(new ValidationIssueDto(
                Field: "effectiveDate",
                Severity: "blocking",
                Message: "Effective date must be a recognizable calendar date.",
                Confidence: 0.88d));
        }

        if (fields.TryGetValue("requestedLimit", out var requestedLimit)
            && !string.IsNullOrWhiteSpace(requestedLimit)
            && !decimal.TryParse(requestedLimit, NumberStyles.Number, CultureInfo.InvariantCulture, out requestedLimitValue))
        {
            issues.Add(new ValidationIssueDto(
                Field: "requestedLimit",
                Severity: "blocking",
                Message: "Requested limit must be a numeric value.",
                Confidence: 0.88d));
        }
        else if (!string.IsNullOrWhiteSpace(requestedLimit) && requestedLimitValue <= 0)
        {
            issues.Add(new ValidationIssueDto(
                Field: "requestedLimit",
                Severity: "blocking",
                Message: "Requested limit must be greater than zero.",
                Confidence: 0.9d));
        }

        if (fields.TryGetValue("deductible", out var deductible)
            && !string.IsNullOrWhiteSpace(deductible)
            && !decimal.TryParse(deductible, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
        {
            issues.Add(new ValidationIssueDto(
                Field: "deductible",
                Severity: "warning",
                Message: "Deductible could not be normalized into a numeric value.",
                Confidence: 0.7d));
        }

        if (fields.TryGetValue("priorLossesDeclared", out var priorLosses)
            && string.Equals(priorLosses, "Yes", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(new ValidationIssueDto(
                Field: "priorLossesDeclared",
                Severity: "warning",
                Message: "Prior losses were declared. Call out the underwriting review step during the demo.",
                Confidence: 0.64d));
        }

        if (!articles.Any())
        {
            issues.Add(new ValidationIssueDto(
                Field: "knowledge",
                Severity: "warning",
                Message: "No knowledge articles matched this submission. Validation is relying on baseline rules only.",
                Confidence: 0.5d));
        }

        var summary = issues.Any(issue => issue.Severity == "blocking")
            ? "Validation found blocking issues that require review before sync."
            : issues.Count > 0
                ? "Validation completed with warnings."
                : "Validation passed with no blocking issues.";

        return Task.FromResult(new ValidationResult(issues, summary));
    }
}
