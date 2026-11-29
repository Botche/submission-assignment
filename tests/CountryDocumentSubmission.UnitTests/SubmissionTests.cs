using CountryDocumentSubmission.Domain.Entities;
using CountryDocumentSubmission.Domain.Enums;
using CountryDocumentSubmission.Domain.Exceptions;

namespace CountryDocumentSubmission.UnitTests;

public class SubmissionTests
{
    private static readonly Guid EditorId = Guid.NewGuid();
    private static readonly Guid ReviewerId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);

    private static Submission NewDraft() => Submission.Create(Guid.NewGuid(), "Budget decision", EditorId, Guid.NewGuid(), Now);

    private static Submission InStatus(SubmissionStatus status)
    {
        var s = NewDraft();
        switch (status)
        {
            case SubmissionStatus.Draft: break;
            case SubmissionStatus.PendingReview: s.Submit(ReviewerId); break;
            case SubmissionStatus.Returned: s.Submit(ReviewerId); s.Return("Fix it"); break;
            case SubmissionStatus.Approved: s.Submit(ReviewerId); s.Approve(); break;
            case SubmissionStatus.Completed: s.Submit(ReviewerId); s.Approve(); s.Distribute("Ministry", Now); break;
            case SubmissionStatus.Cancelled: s.Cancel("No longer needed"); break;
        }
        return s;
    }

    [Fact]
    public void Create_starts_as_draft_with_document()
    {
        var documentId = Guid.NewGuid();
        var s = Submission.Create(Guid.NewGuid(), "  Title  ", EditorId, documentId, Now);

        Assert.Equal(SubmissionStatus.Draft, s.Status);
        Assert.Equal(documentId, s.DocumentId);
        Assert.Equal("Title", s.Title);
    }

    [Fact]
    public void Create_without_document_fails()
    {
        Assert.Throws<DomainValidationException>(() => Submission.Create(Guid.NewGuid(), "Title", EditorId, Guid.Empty, Now));
    }

    [Fact]
    public void Happy_path_reaches_completed()
    {
        var s = NewDraft();

        s.Submit(ReviewerId);
        Assert.Equal(SubmissionStatus.PendingReview, s.Status);
        Assert.Equal(ReviewerId, s.AssignedReviewerId);

        s.Approve();
        Assert.Equal(SubmissionStatus.Approved, s.Status);

        s.Distribute("Ministry of Culture", Now);
        Assert.Equal(SubmissionStatus.Completed, s.Status);
        Assert.Equal("Ministry of Culture", s.RecipientName);
        Assert.Equal(Now, s.CompletedAt);
    }

    [Fact]
    public void Returned_submission_can_get_new_document_and_be_resubmitted()
    {
        var s = InStatus(SubmissionStatus.Returned);
        var v2 = Guid.NewGuid();

        s.ReplaceDocument(v2);
        s.Submit(ReviewerId);
        s.Approve();

        Assert.Equal(v2, s.DocumentId);
        Assert.True(s.IsDocumentApproved);
    }

    [Theory]
    [InlineData(SubmissionStatus.Draft)]
    [InlineData(SubmissionStatus.PendingReview)]
    [InlineData(SubmissionStatus.Returned)]
    public void Cancel_is_allowed_before_approval(SubmissionStatus status)
    {
        var s = InStatus(status);
        s.Cancel("Duplicate");
        Assert.Equal(SubmissionStatus.Cancelled, s.Status);
    }

    [Theory]
    [InlineData(SubmissionStatus.Draft)]
    [InlineData(SubmissionStatus.Returned)]
    [InlineData(SubmissionStatus.Approved)]
    [InlineData(SubmissionStatus.Completed)]
    [InlineData(SubmissionStatus.Cancelled)]
    public void Approve_requires_pending_review(SubmissionStatus status)
    {
        Assert.Throws<InvalidStateTransitionException>(() => InStatus(status).Approve());
    }

    [Theory]
    [InlineData(SubmissionStatus.Draft)]
    [InlineData(SubmissionStatus.Returned)]
    [InlineData(SubmissionStatus.Approved)]
    [InlineData(SubmissionStatus.Completed)]
    [InlineData(SubmissionStatus.Cancelled)]
    public void Return_requires_pending_review(SubmissionStatus status)
    {
        Assert.Throws<InvalidStateTransitionException>(() => InStatus(status).Return("comment"));
    }

    [Theory]
    [InlineData(SubmissionStatus.Draft)]
    [InlineData(SubmissionStatus.PendingReview)]
    [InlineData(SubmissionStatus.Returned)]
    [InlineData(SubmissionStatus.Completed)]
    [InlineData(SubmissionStatus.Cancelled)]
    public void Distribute_requires_approval(SubmissionStatus status)
    {
        Assert.Throws<InvalidStateTransitionException>(() => InStatus(status).Distribute("Ministry", Now));
    }

    [Theory]
    [InlineData(SubmissionStatus.PendingReview)]
    [InlineData(SubmissionStatus.Approved)]
    [InlineData(SubmissionStatus.Completed)]
    [InlineData(SubmissionStatus.Cancelled)]
    public void Submit_requires_draft_or_returned(SubmissionStatus status)
    {
        Assert.Throws<InvalidStateTransitionException>(() => InStatus(status).Submit(ReviewerId));
    }

    [Theory]
    [InlineData(SubmissionStatus.Approved)]
    [InlineData(SubmissionStatus.Completed)]
    [InlineData(SubmissionStatus.Cancelled)]
    public void Cancel_is_rejected_after_approval_or_when_terminal(SubmissionStatus status)
    {
        Assert.Throws<InvalidStateTransitionException>(() => InStatus(status).Cancel("reason"));
    }

    [Theory]
    [InlineData(SubmissionStatus.PendingReview)]
    [InlineData(SubmissionStatus.Approved)]
    [InlineData(SubmissionStatus.Completed)]
    [InlineData(SubmissionStatus.Cancelled)]
    public void Document_and_title_are_locked_outside_draft_and_returned(SubmissionStatus status)
    {
        var s = InStatus(status);
        Assert.Throws<InvalidStateTransitionException>(() => s.ReplaceDocument(Guid.NewGuid()));
        Assert.Throws<InvalidStateTransitionException>(() => s.ChangeTitle("New"));
    }

    [Fact]
    public void Approved_document_is_the_one_that_was_submitted()
    {
        var s = NewDraft();
        var submittedDocument = s.DocumentId;

        s.Submit(ReviewerId);
        s.Approve();

        Assert.Equal(submittedDocument, s.DocumentId);
        Assert.Throws<InvalidStateTransitionException>(() => s.ReplaceDocument(Guid.NewGuid()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Return_without_comment_fails(string? comment)
    {
        var s = InStatus(SubmissionStatus.PendingReview);
        Assert.Throws<DomainValidationException>(() => s.Return(comment!));
        Assert.Equal(SubmissionStatus.PendingReview, s.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Cancel_without_reason_fails(string? reason)
    {
        Assert.Throws<DomainValidationException>(() => NewDraft().Cancel(reason!));
    }

    [Fact]
    public void Distribute_without_recipient_fails()
    {
        Assert.Throws<DomainValidationException>(() => InStatus(SubmissionStatus.Approved).Distribute(" ", Now));
    }

    [Fact]
    public void Creator_cannot_be_assigned_as_reviewer()
    {
        var s = NewDraft();
        Assert.Throws<DomainValidationException>(() => s.Submit(EditorId));
        Assert.Equal(SubmissionStatus.Draft, s.Status);
    }
}
