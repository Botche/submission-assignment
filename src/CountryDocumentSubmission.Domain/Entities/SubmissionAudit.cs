using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Domain.Entities;

/// <summary>Append-only record of a workflow action. Also the source of review-round history.</summary>
public class SubmissionAudit
{
    public long Id { get; private set; }
    public Guid SubmissionId { get; private set; }
    public Guid? DocumentId { get; private set; }
    public int ActorId { get; private set; }
    public AuditAction Action { get; private set; }
    public SubmissionStatus? FromStatus { get; private set; }
    public SubmissionStatus ToStatus { get; private set; }
    public int? ReviewerId { get; private set; }
    public string? Comment { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    private SubmissionAudit() { }

    public static SubmissionAudit Record(
        Guid submissionId,
        int actorId,
        AuditAction action,
        SubmissionStatus? fromStatus,
        SubmissionStatus toStatus,
        DateTimeOffset occurredAt,
        Guid? documentId = null,
        int? reviewerId = null,
        string? comment = null) => new()
    {
        SubmissionId = submissionId,
        ActorId = actorId,
        Action = action,
        FromStatus = fromStatus,
        ToStatus = toStatus,
        OccurredAt = occurredAt,
        DocumentId = documentId,
        ReviewerId = reviewerId,
        Comment = comment
    };
}
