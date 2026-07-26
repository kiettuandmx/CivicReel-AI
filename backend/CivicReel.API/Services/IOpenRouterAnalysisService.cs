using CivicReel.API.DTOs;

namespace CivicReel.API.Services;

public interface IOpenRouterAnalysisService
{
    Task<string> AnalyzeAsync(
        IReadOnlyList<PdfPageText> pages,
        CancellationToken cancellationToken,
        string? retryInstruction = null);
}
