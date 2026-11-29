using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Application.Dtos;

public sealed record AuditEntryDto(
    long Id,
    AuditAction Action,
    int ActorId,
    string ActorName,
    SubmissionStatus? FromStatus,
    SubmissionStatus ToStatus,
    Guid? DocumentId,
    int? DocumentVersion,
    int? ReviewerId,
    string? Comment,
    DateTime OccurredAt);
