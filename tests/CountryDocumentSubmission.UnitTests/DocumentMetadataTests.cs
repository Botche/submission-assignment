using CountryDocumentSubmission.Domain.Entities;
using CountryDocumentSubmission.Domain.Exceptions;

namespace CountryDocumentSubmission.UnitTests;

public class DocumentMetadataTests
{
    private static DocumentMetadata NewDocument(Guid? submissionId = null) => DocumentMetadata.Create(
        1, "decision.pdf", "application/pdf", 10, "hash", "blob", Guid.NewGuid(), DateTime.UnixEpoch, submissionId);

    [Fact]
    public void New_document_can_be_linked_to_a_submission()
    {
        var doc = NewDocument();
        var submissionId = Guid.NewGuid();

        doc.LinkToSubmission(submissionId);

        Assert.Equal(submissionId, doc.SubmissionId);
    }

    [Fact]
    public void Document_cannot_be_moved_to_another_submission()
    {
        var doc = NewDocument(Guid.NewGuid());
        Assert.Throws<InvalidStateTransitionException>(() => doc.LinkToSubmission(Guid.NewGuid()));
    }
}
