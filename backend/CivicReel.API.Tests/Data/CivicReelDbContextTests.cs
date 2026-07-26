using CivicReel.API.Data;
using CivicReel.API.Models;
using Microsoft.EntityFrameworkCore;

namespace CivicReel.API.Tests.Data;

public sealed class CivicReelDbContextTests
{
    [Fact]
    public void Model_HasUniqueDocumentPageNumberIndex()
    {
        var options = new DbContextOptionsBuilder<CivicReelDbContext>()
            .UseMySQL("Server=localhost;Database=model_test;User=test;Password=test")
            .Options;
        using var db = new CivicReelDbContext(options);

        var index = db.Model.FindEntityType(typeof(DocumentPage))!
            .GetIndexes()
            .Single(item => item.Properties.Select(property => property.Name)
                .SequenceEqual([
                    nameof(DocumentPage.DocumentId),
                    nameof(DocumentPage.PageNumber),
                ]));

        Assert.True(index.IsUnique);
    }

    [Fact]
    public void Model_StoresAnalysisPayloadsAsLongText()
    {
        var options = new DbContextOptionsBuilder<CivicReelDbContext>()
            .UseMySQL("Server=localhost;Database=model_test;User=test;Password=test")
            .Options;
        using var db = new CivicReelDbContext(options);
        var documentType = db.Model.FindEntityType(typeof(Document))!;

        Assert.Equal(
            "longtext",
            documentType.FindProperty(nameof(Document.AnalysisJson))!.GetColumnType());
        Assert.Equal(
            "longtext",
            documentType.FindProperty(nameof(Document.ConfirmedAnalysisJson))!.GetColumnType());
    }
}
