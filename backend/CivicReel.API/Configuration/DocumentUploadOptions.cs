namespace CivicReel.API.Configuration;

public sealed class DocumentUploadOptions
{
    public const string SectionName = "DocumentUpload";

    public long MaxFileSizeBytes { get; init; } = 20 * 1024 * 1024;
    public int MaxPageCount { get; init; } = 50;
    public string StoragePath { get; init; } = "storage/documents";
}
