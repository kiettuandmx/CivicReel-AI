using CivicReel.API.DTOs;
using CivicReel.API.Models;
using CivicReel.API.Services;

namespace CivicReel.API.Tests.Services;

public sealed class EvidenceSourceCatalogTests
{
    [Fact]
    public void Build_CreatesStableSourceIdsForNonBlankLines()
    {
        PdfPageText[] pages =
        [
            new(
                1,
                "raw one",
                "Tiêu đề\n\nDòng bằng chứng thứ nhất.",
                PageExtractionStatus.Success,
                null),
            new(
                2,
                "raw two",
                "Dòng bằng chứng trang hai.",
                PageExtractionStatus.Success,
                null),
        ];

        var sources = EvidenceSourceCatalog.Build(pages);

        Assert.Collection(
            sources,
            source =>
            {
                Assert.Equal("P1-L1", source.Id);
                Assert.Equal(1, source.PageNumber);
                Assert.Equal("Tiêu đề", source.Quote);
            },
            source =>
            {
                Assert.Equal("P1-L2", source.Id);
                Assert.Equal(1, source.PageNumber);
                Assert.Equal("Dòng bằng chứng thứ nhất.", source.Quote);
            },
            source =>
            {
                Assert.Equal("P2-L1", source.Id);
                Assert.Equal(2, source.PageNumber);
                Assert.Equal("Dòng bằng chứng trang hai.", source.Quote);
            });
    }
}
