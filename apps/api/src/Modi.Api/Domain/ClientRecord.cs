namespace Modi.Api.Domain;

public sealed class ClientRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string ClientNumber { get; set; } = string.Empty;

    public string InsuredName { get; set; } = string.Empty;

    public string BrokerName { get; set; } = string.Empty;

    public string BrokerEmail { get; set; } = string.Empty;

    public string RiskAddress { get; set; } = string.Empty;

    public string BusinessDescription { get; set; } = string.Empty;

    public string CoverageType { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<DocumentAsset> Documents { get; set; } = [];

    public ICollection<ActivityRecord> Activities { get; set; } = [];

    public ICollection<QuoteSubmission> QuoteSubmissions { get; set; } = [];
}
