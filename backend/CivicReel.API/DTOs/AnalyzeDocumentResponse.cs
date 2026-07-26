using CivicReel.API.DTOs.Analysis;

namespace CivicReel.API.DTOs;

public sealed record AnalyzeDocumentResponse(
    Guid DocumentId,
    string OriginalFileName,
    int PageCount,
    DocumentAnalysisResult Analysis);
