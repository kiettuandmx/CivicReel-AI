using CivicReel.API.Models;
using Microsoft.EntityFrameworkCore;

namespace CivicReel.API.Data;

public sealed class CivicReelDbContext(DbContextOptions<CivicReelDbContext> options)
    : DbContext(options)
{
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentPage> DocumentPages => Set<DocumentPage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var document = modelBuilder.Entity<Document>();
        document.HasKey(item => item.Id);
        document.Property(item => item.OriginalFileName).HasMaxLength(255).IsRequired();
        document.Property(item => item.StoredFileName).HasMaxLength(80).IsRequired();
        document.Property(item => item.ContentType).HasMaxLength(100).IsRequired();
        document.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
        document.Property(item => item.AnalysisJson).HasColumnType("longtext");
        document.Property(item => item.ConfirmedAnalysisJson).HasColumnType("longtext");
        document.Property(item => item.ErrorMessage).HasMaxLength(500);
        document.HasMany(item => item.Pages)
            .WithOne(item => item.Document)
            .HasForeignKey(item => item.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        var page = modelBuilder.Entity<DocumentPage>();
        page.HasKey(item => item.Id);
        page.HasIndex(item => new { item.DocumentId, item.PageNumber }).IsUnique();
        page.Property(item => item.RawText).HasColumnType("longtext");
        page.Property(item => item.CleanedText).HasColumnType("longtext");
        page.Property(item => item.ExtractionStatus).HasConversion<string>().HasMaxLength(20);
        page.Property(item => item.Warning).HasMaxLength(500);
    }
}
