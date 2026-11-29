namespace CountryDocumentSubmission.Infrastructure.Storage;

public sealed class BlobStorageOptions
{
    public const string SectionName = "BlobStorage";
    public string RootPath { get; set; } = "blobs";
}
