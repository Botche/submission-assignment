namespace CountryDocumentSubmission.Application.Abstractions;

/// <summary>Stores raw file content. Blobs are write-once: they are never overwritten or deleted.</summary>
public interface IBlobStorage
{
    /// <returns>The location to store in the database and use to read the blob back.</returns>
    Task<string> SaveAsync(Stream content, CancellationToken cancellationToken);

    Task<Stream> OpenReadAsync(string location, CancellationToken cancellationToken);
}
