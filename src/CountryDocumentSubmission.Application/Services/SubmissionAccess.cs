using CountryDocumentSubmission.Application.Abstractions;
using CountryDocumentSubmission.Application.Exceptions;
using CountryDocumentSubmission.Domain.Entities;
using CountryDocumentSubmission.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CountryDocumentSubmission.Application.Services;

public sealed class SubmissionAccess(IAppDbContext db, ICurrentUser user)
{
    public async Task<Submission> LoadVisibleAsync(Guid submissionId, CancellationToken ct)
    {
        var submission = await db.Submissions
            .Include(s => s.Country)
            .SingleOrDefaultAsync(s => s.Id == submissionId, ct);

        // 404 rather than 403 for other countries, so the submission's existence is not revealed.
        if (submission is null || !user.CountryIds.Contains(submission.CountryId))
            throw new NotFoundException($"Submission {submissionId} was not found.");

        return submission;
    }

    public void RequireEditor(Submission submission)
    {
        if (!user.HasRole(submission.CountryId, Role.Editor))
            throw new ForbiddenException("Only a Country Editor of this country can perform this action.");
    }

    public void RequireAssignedReviewer(Submission submission)
    {
        var allowed = submission.AssignedReviewerId == user.Id
                      && user.HasRole(submission.CountryId, Role.Reviewer)
                      && submission.CreatedById != user.Id;

        if (!allowed)
            throw new ForbiddenException("Only the assigned Country Reviewer can approve or return this submission.");
    }
}
