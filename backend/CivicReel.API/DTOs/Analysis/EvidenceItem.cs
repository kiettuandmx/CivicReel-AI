namespace CivicReel.API.DTOs.Analysis;

public sealed record EvidenceItem(
    string Field,
    int PageNumber,
    string Quote,
    string Reason);
