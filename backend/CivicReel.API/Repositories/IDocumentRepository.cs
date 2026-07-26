using CivicReel.API.Models;

namespace CivicReel.API.Repositories;

public interface IDocumentRepository
{
    Task AddAsync(
        Document document,
        IReadOnlyList<DocumentPage> pages,
        CancellationToken cancellationToken);

    Task<Document?> FindWithPagesAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
