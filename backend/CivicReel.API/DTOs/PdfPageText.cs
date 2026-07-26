using CivicReel.API.Models;

namespace CivicReel.API.DTOs;

public sealed record PdfPageText(
    int PageNumber,
    string RawText,
    string CleanedText,
    PageExtractionStatus ExtractionStatus,
    string? Warning);
