using CivicReel.API.DTOs;
using CivicReel.API.Models;
using CivicReel.API.Services;

namespace CivicReel.API.Tests.Services;

public sealed class PdfTextCleaningServiceTests
{
    [Fact]
    public void Clean_NormalizesTechnicalWhitespaceWithoutChangingMeaning()
    {
        var service = new PdfTextCleaningService();
        var pages = new[]
        {
            new PdfPageText(
                1,
                "  CƠ QUAN A\r\n\r\n\r\nNgày 26/07/2026   \r\nSố liệu: 1.250\r\n",
                string.Empty,
                PageExtractionStatus.Success,
                null),
        };

        var result = service.Clean(pages);

        Assert.Equal(
            "CƠ QUAN A\n\nNgày 26/07/2026\nSố liệu: 1.250",
            result[0].CleanedText);
        Assert.Equal(pages[0].RawText, result[0].RawText);
    }

    [Fact]
    public void Clean_PreservesHeadingsListsAndOfficialInformation()
    {
        var service = new PdfTextCleaningService();
        var raw = "QUY ĐỊNH 12\n- Không xóa tên cơ quan\n- Giữ ngày 26/07/2026";
        var pages = new[]
        {
            new PdfPageText(
                1,
                raw,
                string.Empty,
                PageExtractionStatus.Success,
                null),
        };

        var result = service.Clean(pages);

        Assert.Equal(raw, result[0].CleanedText);
    }
}
