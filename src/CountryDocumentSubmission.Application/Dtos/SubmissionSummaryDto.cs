using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Application.Dtos;

public sealed record SubmissionSummaryDto(
    Guid Id,
    string CountryCode,
    string Title,
    SubmissionStatus Status,
    int CreatedById,
    DateTime CreatedAt,
    int? AssignedReviewerId);
