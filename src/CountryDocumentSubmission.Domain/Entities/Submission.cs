using CountryDocumentSubmission.Domain.Enums;
using CountryDocumentSubmission.Domain.Exceptions;

namespace CountryDocumentSubmission.Domain.Entities;

/// <summary>
/// The workflow record. All status transitions live here so the rules are in one place:
/// <code>
/// Draft --submit--> PendingReview --approve--> Approved --distribute--> Completed
///                       |return
///                       v
///                   Returned --submit--> PendingReview
/// Draft / PendingReview / Returned --cancel--> Cancelled
/// </code>
/// </summary>
public class Submission
{
    public Guid Id { get; private set; }
    public int CountryId { get; private set; }
    public string Title { get; private set; } = null!;
    public SubmissionStatus Status { get; private set; }
    public int CreatedById { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>The current document version. After approval this is the approved snapshot and is locked.</summary>
    public Guid DocumentId { get; private set; }

    public int? AssignedReviewerId { get; private set; }
    public string? RecipientName { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>Optimistic concurrency token, regenerated on every save.</summary>
    public Guid RowVersion { get; set; }

    public Country? Country { get; private set; }

    private Submission() { }

    public bool CanChangeDocument => Status is SubmissionStatus.Draft or SubmissionStatus.Returned;

    public bool IsDocumentApproved => Status is SubmissionStatus.Approved or SubmissionStatus.Completed;

    public static Submission Create(int countryId, string title, int createdById, Guid documentId, DateTimeOffset now)
    {
        if (documentId == Guid.Empty) throw new DomainValidationException("A submission requires a document.");

        return new Submission
        {
            Id = Guid.NewGuid(),
            CountryId = countryId,
            Title = RequireText(title, "Title"),
            Status = SubmissionStatus.Draft,
            CreatedById = createdById,
            CreatedAt = now,
            DocumentId = documentId,
            RowVersion = Guid.NewGuid()
        };
    }

    public void ChangeTitle(string title)
    {
        EnsureDocumentEditable("change the title");
        Title = RequireText(title, "Title");
    }

    /// <summary>Points the submission at a newly uploaded version. Earlier versions stay untouched.</summary>
    public void ReplaceDocument(Guid documentId)
    {
        EnsureDocumentEditable("upload a new document version");
        if (documentId == Guid.Empty) throw new DomainValidationException("Document id is required.");
        DocumentId = documentId;
    }

    public void Submit(int reviewerId)
    {
        EnsureStatus("submit", SubmissionStatus.Draft, SubmissionStatus.Returned);
        if (reviewerId == CreatedById)
            throw new DomainValidationException("The creator of a submission cannot be its reviewer.");

        AssignedReviewerId = reviewerId;
        Status = SubmissionStatus.PendingReview;
    }

    public void Approve()
    {
        EnsureStatus("approve", SubmissionStatus.PendingReview);
        Status = SubmissionStatus.Approved;
    }

    public void Return(string comment)
    {
        RequireText(comment, "A comment");
        EnsureStatus("return", SubmissionStatus.PendingReview);
        Status = SubmissionStatus.Returned;
    }

    public void Distribute(string recipient, DateTimeOffset now)
    {
        var name = RequireText(recipient, "Recipient");
        EnsureStatus("distribute", SubmissionStatus.Approved);
        RecipientName = name;
        CompletedAt = now;
        Status = SubmissionStatus.Completed;
    }

    public void Cancel(string reason)
    {
        RequireText(reason, "A reason");
        EnsureStatus("cancel", SubmissionStatus.Draft, SubmissionStatus.PendingReview, SubmissionStatus.Returned);
        Status = SubmissionStatus.Cancelled;
    }

    /// <summary>Throws if the document is locked (only Draft and Returned allow changes).</summary>
    public void EnsureDocumentEditable(string action = "change the document")
    {
        if (!CanChangeDocument)
            throw new InvalidStateTransitionException($"Cannot {action} when the submission is {Status}.");
    }

    private void EnsureStatus(string action, params SubmissionStatus[] allowed)
    {
        if (!allowed.Contains(Status))
            throw new InvalidStateTransitionException($"Cannot {action} a submission that is {Status}.");
    }

    private static string RequireText(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new DomainValidationException($"{field} is required.");
        return value.Trim();
    }
}
