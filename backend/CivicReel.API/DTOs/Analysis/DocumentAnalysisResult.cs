namespace CivicReel.API.DTOs.Analysis;

public sealed record DocumentAnalysisResult(
    string Topic,
    string Objective,
    string PrimaryAudience,
    string SecondaryAudience,
    string CoreMessage,
    string CallToAction,
    IReadOnlyList<string> MandatoryInformation,
    IReadOnlyList<string> UnclearOrMissingInformation,
    IReadOnlyList<EvidenceItem> Evidence);
