using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Application.Dtos;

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
