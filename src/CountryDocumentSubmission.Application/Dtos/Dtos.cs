using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Application.Dtos;

public sealed record FileUpload(string FileName, string ContentType, long Length, Stream Content);

public sealed record DocumentDto(
    Guid Id,
    int Version,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    int UploadedById,
    DateTime UploadedAt);

public sealed record SubmissionDto(
    Guid Id,
    string CountryCode,
    string Title,
    SubmissionStatus Status,
    int CreatedById,
    DateTime CreatedAt,
    int? AssignedReviewerId,
    string? RecipientName,
    DateTime? CompletedAt,
    DocumentDto CurrentDocument,
    Guid? ApprovedDocumentId);

public sealed record SubmissionSummaryDto(
    Guid Id,
    string CountryCode,
    string Title,
    SubmissionStatus Status,
    int CreatedById,
    DateTime CreatedAt,
    int? AssignedReviewerId);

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

public sealed record ReviewerDto(int Id, string Name);

public sealed record DocumentContent(Stream Content, string ContentType, string FileName);
