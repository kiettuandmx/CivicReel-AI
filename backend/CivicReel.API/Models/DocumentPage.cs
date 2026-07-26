namespace CivicReel.API.Models;

public sealed class DocumentPage
{
    private DocumentPage()
    {
    }

    private DocumentPage(
        Guid documentId,
        int pageNumber,
        string rawText,
        string cleanedText,
        PageExtractionStatus extractionStatus,
        string? warning)
    {
        Id = Guid.NewGuid();
        DocumentId = documentId;
        PageNumber = pageNumber;
        RawText = rawText;
        CleanedText = cleanedText;
        ExtractionStatus = extractionStatus;
        Warning = warning;
    }

    public Guid Id { get; private set; }
    public Guid DocumentId { get; private set; }
    public int PageNumber { get; private set; }
    public string RawText { get; private set; } = string.Empty;
    public string CleanedText { get; private set; } = string.Empty;
    public PageExtractionStatus ExtractionStatus { get; private set; }
    public string? Warning { get; private set; }
    public Document Document { get; private set; } = null!;

    public static DocumentPage Create(
        Guid documentId,
        int pageNumber,
        string rawText,
        string cleanedText,
        PageExtractionStatus extractionStatus,
        string? warning)
    {
        return new DocumentPage(
            documentId,
            pageNumber,
            rawText,
            cleanedText,
            extractionStatus,
            warning);
    }
}
