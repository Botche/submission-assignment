using CountryDocumentSubmission.Application.Abstractions;
using CountryDocumentSubmission.Application.Dtos;
using CountryDocumentSubmission.Application.Exceptions;
using CountryDocumentSubmission.Domain.Entities;
using CountryDocumentSubmission.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CountryDocumentSubmission.Application.Services;

public sealed class SubmissionService(
    IAppDbContext db,
    ICurrentUser user,
    SubmissionAccess access,
    DocumentUploader uploader,
    TimeProvider clock)
{
    public async Task<Guid> CreateAsync(string countryCode, string title, FileUpload? file, CancellationToken ct)
    {
        var country = await db.Countries.SingleOrDefaultAsync(c => c.Code == countryCode.ToUpper(), ct)
                      ?? throw new ValidationException($"Unknown country '{countryCode}'.");

        if (!user.HasRole(country.Id, Role.Editor))
            throw new ForbiddenException("Only a Country Editor of this country can create submissions.");

        if (string.IsNullOrWhiteSpace(title)) throw new ValidationException("Title is required.");

        var document = await uploader.StoreAsync(file, version: 1, user.Id, submissionId: null, ct);

        // Document and submission reference each other, so they are saved in steps inside one transaction.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        db.Documents.Add(document);
        await db.SaveChangesAsync(ct);

        var now = clock.GetUtcNow().UtcDateTime;
        var submission = Submission.Create(country.Id, title, user.Id, document.Id, now);
        db.Submissions.Add(submission);
        db.Audits.Add(SubmissionAudit.Record(
            submission.Id, user.Id, AuditAction.Created, null, submission.Status, now, document.Id));
        await db.SaveChangesAsync(ct);

        document.LinkToSubmission(submission.Id);
        await db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);
        return submission.Id;
    }

    public async Task ChangeTitleAsync(Guid submissionId, string title, CancellationToken ct)
    {
        var submission = await access.LoadVisibleAsync(submissionId, ct);
        access.RequireEditor(submission);

        var oldTitle = submission.Title;
        submission.ChangeTitle(title);

        Audit(submission, AuditAction.TitleChanged, submission.Status, comment: $"'{oldTitle}' → '{submission.Title}'");
        await db.SaveChangesAsync(ct);
    }

    public async Task<DocumentDto> UploadDocumentAsync(Guid submissionId, FileUpload? file, CancellationToken ct)
    {
        var submission = await access.LoadVisibleAsync(submissionId, ct);
        access.RequireEditor(submission);

        // Fail before touching blob storage if the document is locked.
        submission.EnsureDocumentEditable("upload a new document version");

        var nextVersion = await db.Documents
            .Where(d => d.SubmissionId == submissionId)
            .MaxAsync(d => (int?)d.Version, ct) + 1 ?? 1;

        var document = await uploader.StoreAsync(file, nextVersion, user.Id, submissionId, ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        db.Documents.Add(document);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Unique (SubmissionId, Version): another upload took this version number first.
            throw new ConflictException($"Version {nextVersion} was uploaded by another request. Reload and try again.");
        }

        submission.ReplaceDocument(document.Id);
        Audit(submission, AuditAction.DocumentUploaded, submission.Status);
        await db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);
        return SubmissionQueries.ToDto(document);
    }

    public async Task SubmitAsync(Guid submissionId, int reviewerId, CancellationToken ct)
    {
        var submission = await access.LoadVisibleAsync(submissionId, ct);
        access.RequireEditor(submission);

        var reviewerEligible = reviewerId != submission.CreatedById && await db.UserCountryRoles.AnyAsync(
            r => r.UserId == reviewerId && r.CountryId == submission.CountryId && r.Role == Role.Reviewer, ct);
        if (!reviewerEligible)
            throw new ValidationException(
                "The selected reviewer must be a Country Reviewer of this country and not the creator.");

        var from = submission.Status;
        submission.Submit(reviewerId);

        Audit(submission, AuditAction.Submitted, from, reviewerId: reviewerId);
        await db.SaveChangesAsync(ct);
    }

    public async Task ApproveAsync(Guid submissionId, string? comment, CancellationToken ct)
    {
        var submission = await access.LoadVisibleAsync(submissionId, ct);
        access.RequireAssignedReviewer(submission);

        var from = submission.Status;
        submission.Approve();

        Audit(submission, AuditAction.Approved, from, reviewerId: user.Id, comment: comment);
        await db.SaveChangesAsync(ct);
    }

    public async Task ReturnAsync(Guid submissionId, string comment, CancellationToken ct)
    {
        var submission = await access.LoadVisibleAsync(submissionId, ct);
        access.RequireAssignedReviewer(submission);

        var from = submission.Status;
        submission.Return(comment);

        Audit(submission, AuditAction.Returned, from, reviewerId: user.Id, comment: comment);
        await db.SaveChangesAsync(ct);
    }

    public async Task DistributeAsync(Guid submissionId, string recipient, CancellationToken ct)
    {
        var submission = await access.LoadVisibleAsync(submissionId, ct);
        access.RequireEditor(submission);

        var from = submission.Status;
        submission.Distribute(recipient, clock.GetUtcNow().UtcDateTime);

        Audit(submission, AuditAction.Distributed, from, comment: $"Recipient: {submission.RecipientName}");
        await db.SaveChangesAsync(ct);
    }

    public async Task CancelAsync(Guid submissionId, string reason, CancellationToken ct)
    {
        var submission = await access.LoadVisibleAsync(submissionId, ct);
        access.RequireEditor(submission);

        var from = submission.Status;
        submission.Cancel(reason);

        Audit(submission, AuditAction.Cancelled, from, comment: reason);
        await db.SaveChangesAsync(ct);
    }

    private void Audit(
        Submission submission, AuditAction action, SubmissionStatus from, int? reviewerId = null, string? comment = null)
    {
        db.Audits.Add(SubmissionAudit.Record(
            submission.Id, user.Id, action, from, submission.Status, clock.GetUtcNow().UtcDateTime,
            submission.DocumentId, reviewerId, comment));
    }
}
