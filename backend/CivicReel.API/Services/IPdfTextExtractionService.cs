using CivicReel.API.DTOs;

namespace CivicReel.API.Services;

public interface IPdfTextExtractionService
{
    IReadOnlyList<PdfPageText> Extract(string absolutePath);
}
