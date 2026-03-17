namespace Modi.Api.Domain;

public sealed class QuoteSubmission
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ClientRecordId { get; set; }

    public ClientRecord ClientRecord { get; set; } = null!;

    public string SubmissionNumber { get; set; } = string.Empty;

    public string Status { get; set; } = "Draft";

    public string InsuredName { get; set; } = string.Empty;

    public string BrokerName { get; set; } = string.Empty;

    public string BrokerEmail { get; set; } = string.Empty;

    public string EffectiveDate { get; set; } = string.Empty;

    public string BusinessDescription { get; set; } = string.Empty;

    public string RiskAddress { get; set; } = string.Empty;

    public string CoverageType { get; set; } = string.Empty;

    public string RequestedLimit { get; set; } = string.Empty;

    public string Deductible { get; set; } = string.Empty;

    public string PriorLossesDeclared { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
