using CivicReel.API.DTOs;

namespace CivicReel.API.Services;

public interface IPdfTextCleaningService
{
    IReadOnlyList<PdfPageText> Clean(IReadOnlyList<PdfPageText> pages);
}
