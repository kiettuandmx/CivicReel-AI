using System.Text.Encodings.Web;
using System.Text.Json;
using CivicReel.API.DTOs;
using CivicReel.API.DTOs.Analysis;
using CivicReel.API.Exceptions;
using CivicReel.API.Models;
using CivicReel.API.Repositories;
using Microsoft.AspNetCore.Http;

namespace CivicReel.API.Services;

public sealed class DocumentAnalysisService(
    IFileStorageService fileStorage,
    IPdfTextExtractionService extraction,
    IPdfTextCleaningService cleaning,
    IOpenRouterAnalysisService openRouter,
    IAnalysisResponseValidator validator,
    IDocumentRepository repository) : IDocumentAnalysisService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public async Task<AnalyzeDocumentResponse> AnalyzeAsync(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var stored = await fileStorage.SavePdfAsync(file, cancellationToken);
        var absolutePath = fileStorage.GetAbsolutePath(stored.StoredFileName);
        var extractedPages = extraction.Extract(absolutePath);
        var cleanedPages = cleaning.Clean(extractedPages);
        var document = Document.CreateProcessing(
            stored.OriginalFileName,
            stored.StoredFileName,
            stored.ContentType,
            stored.FileSize);
        document.SetPageCount(cleanedPages.Count);
        var pages = cleanedPages
            .Select(page => DocumentPage.Create(
                document.Id,
                page.PageNumber,
                page.RawText,
                page.CleanedText,
                page.ExtractionStatus,
                page.Warning))
            .ToArray();

        try
        {
            await repository.AddAsync(document, pages, cancellationToken);
        }
        catch
        {
            await fileStorage.DeleteIfExistsAsync(
                stored.StoredFileName,
                CancellationToken.None);
            throw;
        }

        try
        {
            var validated = await AnalyzeWithEvidenceRetryAsync(
                cleanedPages,
                cancellationToken);
            document.MarkAnalyzed(validated.CanonicalJson);
            await repository.SaveChangesAsync(cancellationToken);
            return new AnalyzeDocumentResponse(
                document.Id,
                document.OriginalFileName,
                document.PageCount,
                validated.Result);
        }
        catch
        {
            document.MarkFailed("Phân tích AI không hoàn tất.");
            await repository.SaveChangesAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task<ValidatedAnalysis> AnalyzeWithEvidenceRetryAsync(
        IReadOnlyList<PdfPageText> pages,
        CancellationToken cancellationToken)
    {
        var aiJson = await openRouter.AnalyzeAsync(pages, cancellationToken);
        try
        {
            return validator.ValidateAiResponse(aiJson, pages);
        }
        catch (AppException exception)
            when (exception.Code == "invalid_ai_evidence")
        {
            var retryJson = await openRouter.AnalyzeAsync(
                pages,
                cancellationToken,
                exception.Message);
            return validator.ValidateAiResponse(retryJson, pages);
        }
    }

    public async Task<ConfirmAnalysisResponse> ConfirmAsync(
        Guid documentId,
        DocumentAnalysisResult analysis,
        CancellationToken cancellationToken)
    {
        var document = await repository.FindWithPagesAsync(
            documentId,
            cancellationToken);
        if (document is null)
        {
            throw new AppException(
                StatusCodes.Status404NotFound,
                "document_not_found",
                "Không tìm thấy tài liệu.");
        }

        if (document.Status is not DocumentStatus.Analyzed
            and not DocumentStatus.Confirmed)
        {
            throw new AppException(
                StatusCodes.Status409Conflict,
                "document_not_confirmable",
                "Tài liệu chưa sẵn sàng để xác nhận.");
        }

        var pageTexts = document.Pages
            .OrderBy(page => page.PageNumber)
            .Select(page => new PdfPageText(
                page.PageNumber,
                page.RawText,
                page.CleanedText,
                page.ExtractionStatus,
                page.Warning))
            .ToArray();
        var json = JsonSerializer.Serialize(analysis, JsonOptions);
        var validated = validator.Validate(json, pageTexts);
        document.MarkConfirmed(validated.CanonicalJson);
        await repository.SaveChangesAsync(cancellationToken);

        return new ConfirmAnalysisResponse(document.Id, validated.Result);
    }
}
