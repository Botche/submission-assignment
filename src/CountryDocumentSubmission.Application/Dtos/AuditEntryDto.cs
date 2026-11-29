using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Application.Dtos;

public sealed record AuditEntryDto(
    Guid Id,
    AuditAction Action,
    Guid ActorId,
    string ActorName,
    SubmissionStatus? FromStatus,
    SubmissionStatus ToStatus,
    Guid? DocumentId,
    int? DocumentVersion,
    Guid? ReviewerId,
    string? Comment,
    DateTime OccurredAt);
