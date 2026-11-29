namespace CountryDocumentSubmission.Api.Contracts;

public sealed class UploadDocumentForm
{
    public IFormFile? File { get; set; }
}
