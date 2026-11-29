using CountryDocumentSubmission.Application.Abstractions;
using CountryDocumentSubmission.Application.Exceptions;
using CountryDocumentSubmission.Domain.Entities;
using CountryDocumentSubmission.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CountryDocumentSubmission.Application.Services;

/// <summary>
/// Central place for the per-country authorization rules. Static role attributes are not enough
/// because a role is only valid for a specific country.
/// </summary>
public sealed class SubmissionAccess(IAppDbContext db, ICurrentUser user)
{
    /// <summary>
    /// Loads a submission the caller may see. Submissions in other countries return 404 so their
    /// existence is not revealed.
    /// </summary>
    public async Task<Submission> LoadVisibleAsync(Guid submissionId, CancellationToken ct)
    {
        var submission = await db.Submissions
            .Include(s => s.Country)
            .SingleOrDefaultAsync(s => s.Id == submissionId, ct);

        if (submission is null || !user.CountryIds.Contains(submission.CountryId))
            throw new NotFoundException($"Submission {submissionId} was not found.");

        return submission;
    }

    public void RequireEditor(Submission submission)
    {
        if (!user.HasRole(submission.CountryId, Role.Editor))
            throw new ForbiddenException("Only a Country Editor of this country can perform this action.");
    }

    /// <summary>
    /// Re-checked at decision time: the caller must be the assigned reviewer, still hold the Reviewer
    /// role in the country, and not be the creator (separation of duties).
    /// </summary>
    public void RequireAssignedReviewer(Submission submission)
    {
        var allowed = submission.AssignedReviewerId == user.Id
                      && user.HasRole(submission.CountryId, Role.Reviewer)
                      && submission.CreatedById != user.Id;

        if (!allowed)
            throw new ForbiddenException("Only the assigned Country Reviewer can approve or return this submission.");
    }
}
