namespace CountryDocumentSubmission.Application.Dtos;

public sealed record DocumentContent(Stream Content, string ContentType, string FileName);
