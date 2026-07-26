using CivicReel.API.DTOs.Analysis;

namespace CivicReel.API.DTOs;

public sealed record ConfirmAnalysisResponse(
    Guid DocumentId,
    DocumentAnalysisResult Analysis);
