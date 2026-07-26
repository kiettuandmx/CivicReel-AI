using CivicReel.API.DTOs;

namespace CivicReel.API.Services;

public sealed record EvidenceSource(
    string Id,
    int PageNumber,
    string Quote);

public static class EvidenceSourceCatalog
{
    public static IReadOnlyList<EvidenceSource> Build(
        IReadOnlyList<PdfPageText> pages)
    {
        var sources = new List<EvidenceSource>();
        foreach (var page in pages)
        {
            var lines = page.CleanedText
                .Replace("\r\n", "\n")
                .Replace('\r', '\n')
                .Split(
                    '\n',
                    StringSplitOptions.RemoveEmptyEntries
                    | StringSplitOptions.TrimEntries);

            for (var index = 0; index < lines.Length; index++)
            {
                sources.Add(new EvidenceSource(
                    $"P{page.PageNumber}-L{index + 1}",
                    page.PageNumber,
                    lines[index]));
            }
        }

        return sources;
    }
}
