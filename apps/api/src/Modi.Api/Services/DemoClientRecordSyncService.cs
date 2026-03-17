using Microsoft.EntityFrameworkCore;
using Modi.Api.Contracts.Ingestion;
using Modi.Api.Domain;
using Modi.Api.Infrastructure;
using Modi.Api.Persistence;

namespace Modi.Api.Services;

internal sealed class DemoClientRecordSyncService : IClientRecordSyncService
{
    public async Task<SyncOperationResult> SyncAsync(ModiDbContext db, IngestionJob job, CancellationToken cancellationToken)
    {
        var fields = JsonDefaults.Deserialize<Dictionary<string, string?>>(job.ExtractedFieldsJson)
            ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        var insuredName = GetField(fields, "insuredName");
        var brokerName = GetField(fields, "brokerName");
        var brokerEmail = GetField(fields, "brokerEmail");
        var riskAddress = GetField(fields, "riskAddress");
        var businessDescription = GetField(fields, "businessDescription");
        var coverageType = GetField(fields, "coverageType");

        var client = await db.ClientRecords
            .FirstOrDefaultAsync(
                record => record.InsuredName == insuredName && record.BrokerEmail == brokerEmail,
                cancellationToken);

        if (client is null)
        {
            var clientCount = await db.ClientRecords.CountAsync(cancellationToken);
            client = new ClientRecord
            {
                ClientNumber = $"CL-{clientCount + 1:0000}",
                InsuredName = insuredName,
                BrokerName = brokerName,
                BrokerEmail = brokerEmail,
                RiskAddress = riskAddress,
                BusinessDescription = businessDescription,
                CoverageType = coverageType,
            };

            db.ClientRecords.Add(client);
        }
        else
        {
            client.BrokerName = brokerName;
            client.RiskAddress = riskAddress;
            client.BusinessDescription = businessDescription;
            client.CoverageType = coverageType;
            client.UpdatedAt = DateTimeOffset.UtcNow;
        }

        job.Document.AttachedClientRecord = client;
        job.Document.Purpose = DocumentPurpose.Attachment;

        var activity = new ActivityRecord
        {
            ClientRecord = client,
            Document = job.Document,
            ActivityType = "DocumentIngested",
            Summary = $"Ingested {job.Document.OriginalFileName} and prepared the quote workflow.",
        };

        db.Activities.Add(activity);
        await db.SaveChangesAsync(cancellationToken);

        var syncResult = new SyncResultDto(
            ClientRecordId: client.Id,
            ClientRecordName: client.InsuredName,
            AttachedDocumentId: job.Document.Id,
            ActivityId: activity.Id,
            QuoteSubmissionId: null,
            Status: "Synced",
            Message: $"Attached the source document to {client.InsuredName} and created an activity.");

        job.ClientRecordId = client.Id;
        job.ActivityId = activity.Id;
        job.SyncResultJson = JsonDefaults.Serialize(syncResult);

        return new SyncOperationResult(
            ClientRecordId: client.Id,
            ClientRecordName: client.InsuredName,
            AttachedDocumentId: job.Document.Id,
            ActivityId: activity.Id,
            Message: syncResult.Message ?? "Client record synced.");
    }

    private static string GetField(IReadOnlyDictionary<string, string?> fields, string key)
    {
        return fields.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : string.Empty;
    }
}
