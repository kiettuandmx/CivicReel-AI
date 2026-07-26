using CivicReel.API.Data;
using CivicReel.API.Models;
using Microsoft.EntityFrameworkCore;

namespace CivicReel.API.Repositories;

public sealed class DocumentRepository(CivicReelDbContext dbContext)
    : IDocumentRepository
{
    public async Task AddAsync(
        Document document,
        IReadOnlyList<DocumentPage> pages,
        CancellationToken cancellationToken)
    {
        dbContext.Documents.Add(document);
        dbContext.DocumentPages.AddRange(pages);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<Document?> FindWithPagesAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return dbContext.Documents
            .Include(document => document.Pages)
            .SingleOrDefaultAsync(document => document.Id == id, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
