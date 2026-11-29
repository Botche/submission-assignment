using System.Security.Cryptography;
using CountryDocumentSubmission.Application.Abstractions;
using CountryDocumentSubmission.Application.Dtos;
using CountryDocumentSubmission.Application.Exceptions;
using CountryDocumentSubmission.Domain.Entities;

namespace CountryDocumentSubmission.Application.Services;

/// <summary>
/// Validates an upload, stores the blob and builds the immutable document snapshot.
/// Size, hash and timestamps are computed here and never taken from the client.
/// </summary>
public sealed class DocumentUploader(IBlobStorage blobStorage, TimeProvider clock)
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024;

    private static readonly Dictionary<string, string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
    };

    /// <summary>
    /// Saves the blob first. If the database step fails afterwards the blob is orphaned; that is an
    /// accepted trade-off for this scope (a cleanup job could remove unreferenced blobs).
    /// </summary>
    public async Task<DocumentMetadata> StoreAsync(
        FileUpload? file, int version, int uploadedById, Guid? submissionId, CancellationToken ct)
    {
        var contentType = Validate(file);

        using var buffer = new MemoryStream();
        await file!.Content.CopyToAsync(buffer, ct);
        if (buffer.Length > MaxFileSizeBytes) throw new ValidationException("File exceeds the 10 MB limit.");

        buffer.Position = 0;
        var sha256 = Convert.ToHexStringLower(await SHA256.HashDataAsync(buffer, ct));

        buffer.Position = 0;
        var location = await blobStorage.SaveAsync(buffer, ct);

        return DocumentMetadata.Create(
            version,
            Path.GetFileName(file.FileName),
            contentType,
            buffer.Length,
            sha256,
            location,
            uploadedById,
            clock.GetUtcNow(),
            submissionId);
    }

    private static string Validate(FileUpload? file)
    {
        if (file is null || file.Length == 0) throw new ValidationException("A non-empty file is required.");
        if (file.Length > MaxFileSizeBytes) throw new ValidationException("File exceeds the 10 MB limit.");

        var extension = Path.GetExtension(file.FileName);
        if (!AllowedTypes.TryGetValue(extension, out var contentType))
            throw new ValidationException("Only PDF and DOCX files are allowed.");

        return contentType;
    }
}
