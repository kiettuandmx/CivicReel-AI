using CivicReel.API.DTOs;
using CivicReel.API.DTOs.Analysis;

namespace CivicReel.API.Services;

public sealed record ValidatedAnalysis(
    DocumentAnalysisResult Result,
    string CanonicalJson);

public interface IAnalysisResponseValidator
{
    ValidatedAnalysis ValidateAiResponse(
        string json,
        IReadOnlyList<PdfPageText> pages);

    ValidatedAnalysis Validate(
        string json,
        IReadOnlyList<PdfPageText> pages);
}
