using CivicReel.API.Configuration;
using CivicReel.API.Exceptions;
using CivicReel.API.Models;
using CivicReel.API.Services;
using CivicReel.API.Tests.TestSupport;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace CivicReel.API.Tests.Services;

public sealed class PdfTextExtractionServiceTests : IDisposable
{
    private readonly TemporaryDirectory temporaryDirectory = new();

    [Fact]
    public void Extract_PreservesPageNumberAndRawTextForEachPage()
    {
        var path = PdfFixtureFactory.Create(
            temporaryDirectory.Path,
            "Page one evidence",
            "Page two evidence");
        var service = CreateService();

        var pages = service.Extract(path);

        Assert.Collection(
            pages,
            page =>
            {
                Assert.Equal(1, page.PageNumber);
                Assert.Contains("Page one evidence", page.RawText);
                Assert.Equal(PageExtractionStatus.Success, page.ExtractionStatus);
            },
            page =>
            {
                Assert.Equal(2, page.PageNumber);
                Assert.Contains("Page two evidence", page.RawText);
                Assert.Equal(PageExtractionStatus.Success, page.ExtractionStatus);
            });
    }

    [Fact]
    public void Extract_RejectsMalformedPdf()
    {
        var path = Path.Combine(temporaryDirectory.Path, "broken.pdf");
        File.WriteAllText(path, "not a PDF");
        var service = CreateService();

        var exception = Assert.Throws<AppException>(() => service.Extract(path));

        Assert.Equal(StatusCodes.Status400BadRequest, exception.StatusCode);
        Assert.Equal("invalid_pdf", exception.Code);
    }

    [Fact]
    public void Extract_RejectsMoreThanConfiguredPageLimit()
    {
        var path = PdfFixtureFactory.Create(
            temporaryDirectory.Path,
            "one",
            "two",
            "three");
        var service = CreateService(maxPageCount: 2);

        var exception = Assert.Throws<AppException>(() => service.Extract(path));

        Assert.Equal(StatusCodes.Status422UnprocessableEntity, exception.StatusCode);
        Assert.Equal("too_many_pages", exception.Code);
    }

    [Fact]
    public void Extract_RejectsPdfWithoutUsableText()
    {
        var path = PdfFixtureFactory.Create(temporaryDirectory.Path, string.Empty);
        var service = CreateService();

        var exception = Assert.Throws<AppException>(() => service.Extract(path));

        Assert.Equal(StatusCodes.Status422UnprocessableEntity, exception.StatusCode);
        Assert.Equal("pdf_has_no_text", exception.Code);
    }

    private static PdfTextExtractionService CreateService(int maxPageCount = 50)
    {
        return new PdfTextExtractionService(Options.Create(new DocumentUploadOptions
        {
            MaxPageCount = maxPageCount,
        }));
    }

    public void Dispose()
    {
        temporaryDirectory.Dispose();
    }
}
