using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Domain.Entities;

public class SubmissionAudit
{
    public Guid Id { get; private set; }
    public Guid SubmissionId { get; private set; }
    public Guid? DocumentId { get; private set; }
    public Guid ActorId { get; private set; }
    public AuditAction Action { get; private set; }
    public SubmissionStatus? FromStatus { get; private set; }
    public SubmissionStatus ToStatus { get; private set; }
    public Guid? ReviewerId { get; private set; }
    public string? Comment { get; private set; }
    public DateTime OccurredAt { get; private set; }

    private SubmissionAudit() { }

    public static SubmissionAudit Record(
        Guid submissionId,
        Guid actorId,
        AuditAction action,
        SubmissionStatus? fromStatus,
        SubmissionStatus toStatus,
        DateTime occurredAt,
        Guid? documentId = null,
        Guid? reviewerId = null,
        string? comment = null) => new()
    {
        Id = Guid.NewGuid(),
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
