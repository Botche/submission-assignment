namespace CountryDocumentSubmission.Api.Contracts;

public sealed class CreateSubmissionForm
{
    public IFormFile? File { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
}

public sealed class UploadDocumentForm
{
    public IFormFile? File { get; set; }
}

public sealed record ChangeTitleRequest(string Title);

public sealed record SubmitRequest(int ReviewerId);

public sealed record ApproveRequest(string? Comment);

public sealed record ReturnRequest(string Comment);

public sealed record DistributeRequest(string Recipient);

public sealed record CancelRequest(string Reason);
