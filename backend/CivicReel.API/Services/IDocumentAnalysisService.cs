using CivicReel.API.DTOs;
using CivicReel.API.DTOs.Analysis;

namespace CivicReel.API.Services;

public interface IDocumentAnalysisService
{
    Task<AnalyzeDocumentResponse> AnalyzeAsync(
        IFormFile? file,
        CancellationToken cancellationToken);

    Task<ConfirmAnalysisResponse> ConfirmAsync(
        Guid documentId,
        DocumentAnalysisResult analysis,
        CancellationToken cancellationToken);
}
