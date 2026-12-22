using PayLink.Application.Catalog;

namespace PayLink.Infrastructure.Persistence;

/// <summary>Stores actor-attributed administrative changes for review.</summary>
public sealed class AdminAuditRepository(PayLinkDbContext db) : IBillerCatalogAuditSink
{
    public async Task RecordAdminActionAsync(Guid actorId, string action, string subjectReference, string reason,
        string changeDetails, DateTimeOffset occurredAt, CancellationToken cancellationToken)
    {
        if (actorId == Guid.Empty || string.IsNullOrWhiteSpace(action)
            || string.IsNullOrWhiteSpace(subjectReference) || string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Actor, action, reference, and reason are required for an audit record.");
        }

        db.AdminAuditRecords.Add(new AdminAuditRecord(Guid.NewGuid(), actorId, action.Trim(), subjectReference.Trim(),
            reason.Trim(), changeDetails ?? string.Empty, occurredAt));
        await db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class AdminAuditRecord(Guid id, Guid actorId, string action, string subjectReference,
    string reason, string changeDetails, DateTimeOffset occurredAt)
{
    public Guid Id { get; private set; } = id;
    public Guid ActorId { get; private set; } = actorId;
    public string Action { get; private set; } = action;
    public string SubjectReference { get; private set; } = subjectReference;
    public string Reason { get; private set; } = reason;
    public string ChangeDetails { get; private set; } = changeDetails;
    public DateTimeOffset OccurredAt { get; private set; } = occurredAt;
}
