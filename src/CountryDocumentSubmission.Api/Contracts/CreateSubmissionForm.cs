namespace CountryDocumentSubmission.Api.Contracts;

public sealed class CreateSubmissionForm
{
    public IFormFile? File { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
}
