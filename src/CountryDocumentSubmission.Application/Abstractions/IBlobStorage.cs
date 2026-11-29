namespace CountryDocumentSubmission.Application.Abstractions;

public interface IBlobStorage
{
    Task<string> SaveAsync(Stream content, CancellationToken cancellationToken);

    Task<Stream> OpenReadAsync(string location, CancellationToken cancellationToken);
}
