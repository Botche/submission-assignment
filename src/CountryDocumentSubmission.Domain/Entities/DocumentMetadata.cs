using CountryDocumentSubmission.Domain.Exceptions;

namespace CountryDocumentSubmission.Domain.Entities;

public class DocumentMetadata
{
    public Guid Id { get; private set; }
    public Guid? SubmissionId { get; private set; }
    public int Version { get; private set; }
    public string FileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public string Sha256 { get; private set; } = null!;
    public string BlobLocation { get; private set; } = null!;
    public int UploadedById { get; private set; }
    public DateTimeOffset UploadedAt { get; private set; }

    private DocumentMetadata() { }

    public static DocumentMetadata Create(
        int version,
        string fileName,
        string contentType,
        long sizeBytes,
        string sha256,
        string blobLocation,
        int uploadedById,
        DateTimeOffset uploadedAt,
        Guid? submissionId = null)
    {
        if (version < 1) throw new DomainValidationException("Version must be 1 or higher.");
        if (string.IsNullOrWhiteSpace(fileName)) throw new DomainValidationException("File name is required.");

        return new DocumentMetadata
        {
            Id = Guid.NewGuid(),
            SubmissionId = submissionId,
            Version = version,
            FileName = fileName,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            Sha256 = sha256,
            BlobLocation = blobLocation,
            UploadedById = uploadedById,
            UploadedAt = uploadedAt
        };
    }

    public void LinkToSubmission(Guid submissionId)
    {
        if (SubmissionId is not null && SubmissionId != submissionId)
            throw new InvalidStateTransitionException("Document is already linked to another submission.");

        SubmissionId = submissionId;
    }
}
