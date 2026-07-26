using CivicReel.API.Configuration;
using CivicReel.API.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace CivicReel.API.Services;

public sealed class FileStorageService : IFileStorageService
{
    private static readonly HashSet<string> AllowedContentTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "application/pdf",
            "application/octet-stream",
        };

    private readonly DocumentUploadOptions options;
    private readonly string storageRoot;

    public FileStorageService(
        IOptions<DocumentUploadOptions> options,
        IHostEnvironment environment)
    {
        this.options = options.Value;
        storageRoot = Path.GetFullPath(
            Path.IsPathRooted(this.options.StoragePath)
                ? this.options.StoragePath
                : Path.Combine(environment.ContentRootPath, this.options.StoragePath));
    }

    public async Task<StoredFile> SavePdfAsync(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null)
        {
            throw new AppException(
                StatusCodes.Status400BadRequest,
                "file_required",
                "Vui lòng chọn một file PDF.");
        }

        if (file.Length <= 0
            || !string.Equals(
                Path.GetExtension(file.FileName),
                ".pdf",
                StringComparison.OrdinalIgnoreCase)
            || !AllowedContentTypes.Contains(file.ContentType))
        {
            throw new AppException(
                StatusCodes.Status400BadRequest,
                "invalid_pdf",
                "File tải lên phải là PDF hợp lệ.");
        }

        if (file.Length > options.MaxFileSizeBytes)
        {
            throw new AppException(
                StatusCodes.Status413PayloadTooLarge,
                "file_too_large",
                "File PDF không được vượt quá 20 MB.");
        }

        Directory.CreateDirectory(storageRoot);
        var storedFileName = $"{Guid.NewGuid():N}.pdf";
        var destinationPath = GetAbsolutePath(storedFileName);

        await using var destination = new FileStream(
            destinationPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);
        await file.CopyToAsync(destination, cancellationToken);

        return new StoredFile(
            Path.GetFileName(file.FileName),
            storedFileName,
            file.ContentType,
            file.Length);
    }

    public Task DeleteIfExistsAsync(
        string storedFileName,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetAbsolutePath(storedFileName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    public string GetAbsolutePath(string storedFileName)
    {
        if (string.IsNullOrWhiteSpace(storedFileName)
            || !string.Equals(
                Path.GetFileName(storedFileName),
                storedFileName,
                StringComparison.Ordinal))
        {
            throw new ArgumentException("Stored file name is invalid.", nameof(storedFileName));
        }

        var path = Path.GetFullPath(Path.Combine(storageRoot, storedFileName));
        var expectedPrefix = storageRoot.TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (!path.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Stored file path is outside the storage root.",
                nameof(storedFileName));
        }

        return path;
    }
}
