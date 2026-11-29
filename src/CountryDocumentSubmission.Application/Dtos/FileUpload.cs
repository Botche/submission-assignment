namespace CountryDocumentSubmission.Application.Dtos;

public sealed record FileUpload(string FileName, string ContentType, long Length, Stream Content);
