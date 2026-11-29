using CountryDocumentSubmission.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace CountryDocumentSubmission.Infrastructure.Storage;

public sealed class BlobStorageOptions
{
    public const string SectionName = "BlobStorage";
    public string RootPath { get; set; } = "blobs";
}

/// <summary>Stores files on local disk under generated names. Swap for Azure Blob / S3 in production.</summary>
public sealed class LocalBlobStorage : IBlobStorage
{
    private readonly string _root;

    public LocalBlobStorage(IOptions<BlobStorageOptions> options)
    {
        _root = Path.GetFullPath(options.Value.RootPath);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Stream content, CancellationToken cancellationToken)
    {
        var name = Guid.NewGuid().ToString("N");

        // CreateNew: a blob is never overwritten.
        await using var file = new FileStream(Path.Combine(_root, name), FileMode.CreateNew, FileAccess.Write);
        await content.CopyToAsync(file, cancellationToken);
        return name;
    }

    public Task<Stream> OpenReadAsync(string location, CancellationToken cancellationToken)
    {
        // Locations are server-generated, but never let a stored value escape the root folder.
        var path = Path.Combine(_root, Path.GetFileName(location));
        return Task.FromResult<Stream>(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read));
    }
}
