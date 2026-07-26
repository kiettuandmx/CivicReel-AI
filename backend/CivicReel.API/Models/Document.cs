namespace CivicReel.API.Models;

public sealed class Document
{
    private Document()
    {
    }

    private Document(
        string originalFileName,
        string storedFileName,
        string contentType,
        long fileSize)
    {
        Id = Guid.NewGuid();
        OriginalFileName = originalFileName;
        StoredFileName = storedFileName;
        ContentType = contentType;
        FileSize = fileSize;
        Status = DocumentStatus.Processing;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public string OriginalFileName { get; private set; } = string.Empty;
    public string StoredFileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long FileSize { get; private set; }
    public int PageCount { get; private set; }
    public DocumentStatus Status { get; private set; }
    public string? AnalysisJson { get; private set; }
    public string? ConfirmedAnalysisJson { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? AnalyzedAt { get; private set; }
    public DateTimeOffset? ConfirmedAt { get; private set; }
    public ICollection<DocumentPage> Pages { get; private set; } = [];

    public static Document CreateProcessing(
        string originalFileName,
        string storedFileName,
        string contentType,
        long fileSize)
    {
        return new Document(originalFileName, storedFileName, contentType, fileSize);
    }

    public void SetPageCount(int pageCount)
    {
        PageCount = pageCount;
    }

    public void MarkAnalyzed(string analysisJson)
    {
        AnalysisJson = analysisJson;
        ErrorMessage = null;
        Status = DocumentStatus.Analyzed;
        AnalyzedAt = DateTimeOffset.UtcNow;
    }

    public void MarkConfirmed(string confirmedAnalysisJson)
    {
        ConfirmedAnalysisJson = confirmedAnalysisJson;
        Status = DocumentStatus.Confirmed;
        ConfirmedAt = DateTimeOffset.UtcNow;
    }

    public void MarkFailed(string errorMessage)
    {
        ErrorMessage = errorMessage;
        AnalysisJson = null;
        Status = DocumentStatus.Failed;
    }
}
