using CivicReel.API.Configuration;
using CivicReel.API.DTOs;
using CivicReel.API.Exceptions;
using CivicReel.API.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using UglyToad.PdfPig.Exceptions;

namespace CivicReel.API.Services;

public sealed class PdfTextExtractionService(
    IOptions<DocumentUploadOptions> options) : IPdfTextExtractionService
{
    private readonly DocumentUploadOptions options = options.Value;

    public IReadOnlyList<PdfPageText> Extract(string absolutePath)
    {
        try
        {
            using var document = PdfDocument.Open(absolutePath);
            if (document.NumberOfPages > options.MaxPageCount)
            {
                throw new AppException(
                    StatusCodes.Status422UnprocessableEntity,
                    "too_many_pages",
                    $"File PDF không được vượt quá {options.MaxPageCount} trang.");
            }

            var pages = new List<PdfPageText>(document.NumberOfPages);
            foreach (var page in document.GetPages())
            {
                try
                {
                    var rawText = ContentOrderTextExtractor.GetText(page) ?? string.Empty;
                    var status = string.IsNullOrWhiteSpace(rawText)
                        ? PageExtractionStatus.Empty
                        : PageExtractionStatus.Success;
                    pages.Add(new PdfPageText(
                        page.Number,
                        rawText,
                        string.Empty,
                        status,
                        status == PageExtractionStatus.Empty
                            ? "Không lấy được chữ từ trang này."
                            : null));
                }
                catch (Exception exception)
                {
                    pages.Add(new PdfPageText(
                        page.Number,
                        string.Empty,
                        string.Empty,
                        PageExtractionStatus.Failed,
                        $"Không thể đọc chữ ở trang {page.Number}: {exception.GetType().Name}."));
                }
            }

            if (pages.All(page => string.IsNullOrWhiteSpace(page.RawText)))
            {
                throw new AppException(
                    StatusCodes.Status422UnprocessableEntity,
                    "pdf_has_no_text",
                    "PDF không có lớp chữ có thể phân tích. Phiên bản hiện tại chưa hỗ trợ OCR.");
            }

            return pages;
        }
        catch (AppException)
        {
            throw;
        }
        catch (PdfDocumentEncryptedException exception)
        {
            throw new AppException(
                StatusCodes.Status400BadRequest,
                "encrypted_pdf",
                "PDF đang được bảo vệ bằng mật khẩu và chưa được hỗ trợ.",
                exception);
        }
        catch (PdfDocumentFormatException exception)
        {
            throw InvalidPdf(exception);
        }
        catch (IOException exception)
        {
            throw InvalidPdf(exception);
        }
        catch (InvalidOperationException exception)
        {
            throw InvalidPdf(exception);
        }
    }

    private static AppException InvalidPdf(Exception exception)
    {
        return new AppException(
            StatusCodes.Status400BadRequest,
            "invalid_pdf",
            "Không thể đọc cấu trúc của file PDF.",
            exception);
    }
}
