using Microsoft.AspNetCore.Http;

namespace CivicReel.API.Services;

public sealed record StoredFile(
    string OriginalFileName,
    string StoredFileName,
    string ContentType,
    long FileSize);

public interface IFileStorageService
{
    Task<StoredFile> SavePdfAsync(
        IFormFile? file,
        CancellationToken cancellationToken);

    Task DeleteIfExistsAsync(
        string storedFileName,
        CancellationToken cancellationToken);

    string GetAbsolutePath(string storedFileName);
}
