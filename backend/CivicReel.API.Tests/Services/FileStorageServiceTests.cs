using System.Text;
using CivicReel.API.Configuration;
using CivicReel.API.Exceptions;
using CivicReel.API.Services;
using CivicReel.API.Tests.TestSupport;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace CivicReel.API.Tests.Services;

public sealed class FileStorageServiceTests : IDisposable
{
    private readonly TemporaryDirectory temporaryDirectory = new();

    [Fact]
    public async Task SavePdfAsync_RejectsMissingFile()
    {
        var service = CreateService();

        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.SavePdfAsync(null, CancellationToken.None));

        Assert.Equal(StatusCodes.Status400BadRequest, exception.StatusCode);
        Assert.Equal("file_required", exception.Code);
    }

    [Fact]
    public async Task SavePdfAsync_RejectsNonPdfExtension()
    {
        var service = CreateService();
        var file = CreateFile("notice.txt", "application/pdf", "content");

        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.SavePdfAsync(file, CancellationToken.None));

        Assert.Equal("invalid_pdf", exception.Code);
    }

    [Fact]
    public async Task SavePdfAsync_RejectsIncompatibleMimeType()
    {
        var service = CreateService();
        var file = CreateFile("notice.pdf", "text/plain", "content");

        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.SavePdfAsync(file, CancellationToken.None));

        Assert.Equal("invalid_pdf", exception.Code);
    }

    [Fact]
    public async Task SavePdfAsync_RejectsFileLargerThanTwentyMegabytes()
    {
        var service = CreateService();
        var file = new FormFile(
            Stream.Null,
            0,
            (20 * 1024 * 1024) + 1,
            "file",
            "large.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf",
        };

        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.SavePdfAsync(file, CancellationToken.None));

        Assert.Equal(StatusCodes.Status413PayloadTooLarge, exception.StatusCode);
        Assert.Equal("file_too_large", exception.Code);
    }

    [Fact]
    public async Task SavePdfAsync_UsesGuidFileNameAndPreservesMetadata()
    {
        var service = CreateService();
        var file = CreateFile("Thông báo.pdf", "application/pdf", "pdf bytes");

        var stored = await service.SavePdfAsync(
            file,
            CancellationToken.None);

        Assert.Equal("Thông báo.pdf", stored.OriginalFileName);
        Assert.Equal("application/pdf", stored.ContentType);
        Assert.EndsWith(".pdf", stored.StoredFileName);
        Assert.True(
            Guid.TryParseExact(
                System.IO.Path.GetFileNameWithoutExtension(stored.StoredFileName),
                "N",
                out _));
        Assert.Equal(
            "pdf bytes",
            await File.ReadAllTextAsync(
                service.GetAbsolutePath(stored.StoredFileName),
                CancellationToken.None));
    }

    [Fact]
    public async Task DeleteIfExistsAsync_DeletesOnlyRequestedStoredFile()
    {
        var service = CreateService();
        var first = await service.SavePdfAsync(
            CreateFile("first.pdf", "application/pdf", "first"),
            CancellationToken.None);
        var second = await service.SavePdfAsync(
            CreateFile("second.pdf", "application/pdf", "second"),
            CancellationToken.None);

        await service.DeleteIfExistsAsync(
            first.StoredFileName,
            CancellationToken.None);

        Assert.False(File.Exists(service.GetAbsolutePath(first.StoredFileName)));
        Assert.True(File.Exists(service.GetAbsolutePath(second.StoredFileName)));
    }

    private FileStorageService CreateService()
    {
        var options = Options.Create(new DocumentUploadOptions
        {
            MaxFileSizeBytes = 20 * 1024 * 1024,
            StoragePath = "storage/documents",
        });
        return new FileStorageService(
            options,
            new TestHostEnvironment(temporaryDirectory.Path));
    }

    private static FormFile CreateFile(
        string fileName,
        string contentType,
        string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType,
        };
    }

    public void Dispose()
    {
        temporaryDirectory.Dispose();
    }
}
