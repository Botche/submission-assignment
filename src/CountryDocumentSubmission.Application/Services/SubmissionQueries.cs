using CountryDocumentSubmission.Application.Abstractions;
using CountryDocumentSubmission.Application.Dtos;
using CountryDocumentSubmission.Application.Exceptions;
using CountryDocumentSubmission.Domain.Entities;
using CountryDocumentSubmission.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CountryDocumentSubmission.Application.Services;

/// <summary>Read side. Every query is scoped to the countries where the caller holds a role.</summary>
public sealed class SubmissionQueries(
    IAppDbContext db,
    ICurrentUser user,
    SubmissionAccess access,
    IBlobStorage blobStorage)
{
    public async Task<IReadOnlyList<SubmissionSummaryDto>> ListAsync(SubmissionStatus? status, CancellationToken ct)
    {
        var countryIds = user.CountryIds;
        var query = db.Submissions.AsNoTracking().Where(s => countryIds.Contains(s.CountryId));
        if (status is not null) query = query.Where(s => s.Status == status);

        return await query
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new SubmissionSummaryDto(
                s.Id, s.Country!.Code, s.Title, s.Status, s.CreatedById, s.CreatedAt, s.AssignedReviewerId))
            .ToListAsync(ct);
    }

    public async Task<SubmissionDto> GetAsync(Guid submissionId, CancellationToken ct)
    {
        var submission = await access.LoadVisibleAsync(submissionId, ct);
        var current = await db.Documents.AsNoTracking().SingleAsync(d => d.Id == submission.DocumentId, ct);

        return new SubmissionDto(
            submission.Id,
            submission.Country!.Code,
            submission.Title,
            submission.Status,
            submission.CreatedById,
            submission.CreatedAt,
            submission.AssignedReviewerId,
            submission.RecipientName,
            submission.CompletedAt,
            ToDto(current),
            // Safe because the document is locked once approved.
            submission.IsDocumentApproved ? submission.DocumentId : null);
    }

    public async Task<IReadOnlyList<DocumentDto>> ListDocumentsAsync(Guid submissionId, CancellationToken ct)
    {
        await access.LoadVisibleAsync(submissionId, ct);

        var documents = await db.Documents.AsNoTracking()
            .Where(d => d.SubmissionId == submissionId)
            .OrderBy(d => d.Version)
            .ToListAsync(ct);

        return documents.Select(ToDto).ToList();
    }

    public async Task<DocumentContent> GetDocumentContentAsync(Guid submissionId, int version, CancellationToken ct)
    {
        await access.LoadVisibleAsync(submissionId, ct);

        var document = await db.Documents.AsNoTracking()
                           .SingleOrDefaultAsync(d => d.SubmissionId == submissionId && d.Version == version, ct)
                       ?? throw new NotFoundException($"Document version {version} was not found.");

        var stream = await blobStorage.OpenReadAsync(document.BlobLocation, ct);
        return new DocumentContent(stream, document.ContentType, document.FileName);
    }

    /// <summary>The audit trail, oldest first. Review rounds are the Submitted → Approved/Returned pairs.</summary>
    public async Task<IReadOnlyList<AuditEntryDto>> GetHistoryAsync(Guid submissionId, CancellationToken ct)
    {
        await access.LoadVisibleAsync(submissionId, ct);

        return await (
                from a in db.Audits.AsNoTracking()
                join actor in db.Users on a.ActorId equals actor.Id
                join d in db.Documents on a.DocumentId equals d.Id into docs
                from d in docs.DefaultIfEmpty()
                where a.SubmissionId == submissionId
                orderby a.Id
                select new AuditEntryDto(
                    a.Id, a.Action, a.ActorId, actor.Name, a.FromStatus, a.ToStatus,
                    a.DocumentId, d == null ? null : d.Version, a.ReviewerId, a.Comment, a.OccurredAt))
            .ToListAsync(ct);
    }

    /// <summary>Reviewers the caller could assign in a country (excludes the caller, who would be the creator).</summary>
    public async Task<IReadOnlyList<ReviewerDto>> GetEligibleReviewersAsync(string countryCode, CancellationToken ct)
    {
        var country = await db.Countries.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Code == countryCode.ToUpper(), ct);

        if (country is null || !user.CountryIds.Contains(country.Id))
            throw new NotFoundException($"Country '{countryCode}' was not found.");

        return await db.UserCountryRoles.AsNoTracking()
            .Where(r => r.CountryId == country.Id && r.Role == Role.Reviewer && r.UserId != user.Id)
            .OrderBy(r => r.User!.Name)
            .Select(r => new ReviewerDto(r.UserId, r.User!.Name))
            .ToListAsync(ct);
    }

    internal static DocumentDto ToDto(DocumentMetadata d) => new(
        d.Id, d.Version, d.FileName, d.ContentType, d.SizeBytes, d.Sha256, d.UploadedById, d.UploadedAt);
}
