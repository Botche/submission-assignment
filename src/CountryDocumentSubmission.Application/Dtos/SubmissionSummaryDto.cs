using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Application.Dtos;

public sealed record SubmissionSummaryDto(
    Guid Id,
    string CountryCode,
    string Title,
    SubmissionStatus Status,
    Guid CreatedById,
    DateTime CreatedAt,
    Guid? AssignedReviewerId);
