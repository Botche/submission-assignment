namespace CountryDocumentSubmission.Application.Dtos;

public sealed record DocumentDto(
    Guid Id,
    int Version,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    Guid UploadedById,
    DateTime UploadedAt);
