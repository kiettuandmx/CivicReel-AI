using System.Text;
using CivicReel.API.DTOs;
using CivicReel.API.DTOs.Analysis;
using CivicReel.API.Exceptions;
using CivicReel.API.Models;
using CivicReel.API.Repositories;
using CivicReel.API.Services;
using Microsoft.AspNetCore.Http;

namespace CivicReel.API.Tests.Services;

public sealed class DocumentAnalysisServiceTests
{
    private const string AiJson =
        """
        {
          "topic":"An toàn giao thông",
          "objective":"Giảm vi phạm",
          "primaryAudience":"Người đi xe máy",
          "secondaryAudience":"Gia đình",
          "coreMessage":"Không lái xe sau khi uống rượu bia",
          "callToAction":"Tuân thủ quy định",
          "mandatoryInformation":["Nghị định 100"],
          "unclearOrMissingInformation":[],
          "evidence":[{
            "field":"coreMessage",
            "sourceId":"P1-L1",
            "reason":"Căn cứ trực tiếp"
          }]
        }
        """;

    [Fact]
    public async Task AnalyzeAsync_PersistsPagesBeforeAiAndStoresOriginalAnalysis()
    {
        var repository = new FakeDocumentRepository();
        var openRouter = new FakeOpenRouterService
        {
            BeforeReturn = () => Assert.NotNull(repository.Document),
            Json = AiJson,
        };
        var service = CreateService(repository, openRouter);

        var response = await service.AnalyzeAsync(CreatePdf(), CancellationToken.None);

        Assert.Equal(repository.Document!.Id, response.DocumentId);
        Assert.Equal(DocumentStatus.Analyzed, repository.Document.Status);
        Assert.NotNull(repository.Document.AnalysisJson);
        Assert.Null(repository.Document.ConfirmedAnalysisJson);
        var page = Assert.Single(repository.Pages);
        Assert.Equal("raw source", page.RawText);
        Assert.Equal("Không lái xe sau khi uống rượu bia.", page.CleanedText);
    }

    [Fact]
    public async Task AnalyzeAsync_MarksDocumentFailedWhenAiFails()
    {
        var repository = new FakeDocumentRepository();
        var openRouter = new FakeOpenRouterService
        {
            Exception = new InvalidOperationException("secret upstream detail"),
        };
        var service = CreateService(repository, openRouter);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AnalyzeAsync(CreatePdf(), CancellationToken.None));

        Assert.Equal(DocumentStatus.Failed, repository.Document!.Status);
        Assert.Null(repository.Document.AnalysisJson);
        Assert.DoesNotContain("secret upstream detail", repository.Document.ErrorMessage);
    }

    [Fact]
    public async Task AnalyzeAsync_RetriesOnceWhenEvidenceIsInvalid()
    {
        var invalidJson = AiJson.Replace(
            "P1-L1",
            "P9-L9");
        var repository = new FakeDocumentRepository();
        var openRouter = new FakeOpenRouterService();
        openRouter.Responses.Enqueue(invalidJson);
        openRouter.Responses.Enqueue(AiJson);
        var service = CreateService(repository, openRouter);

        var response = await service.AnalyzeAsync(
            CreatePdf(),
            CancellationToken.None);

        Assert.Equal(2, openRouter.CallCount);
        Assert.Null(openRouter.RetryInstructions[0]);
        Assert.Contains(
            "sourceId không tồn tại",
            openRouter.RetryInstructions[1]);
        Assert.Equal(DocumentStatus.Analyzed, repository.Document!.Status);
        Assert.Equal("An toàn giao thông", response.Analysis.Topic);
    }

    [Fact]
    public async Task AnalyzeAsync_DoesNotRetryInvalidJson()
    {
        var repository = new FakeDocumentRepository();
        var openRouter = new FakeOpenRouterService { Json = "{not-json" };
        var service = CreateService(repository, openRouter);

        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.AnalyzeAsync(CreatePdf(), CancellationToken.None));

        Assert.Equal("invalid_ai_response", exception.Code);
        Assert.Equal(1, openRouter.CallCount);
        Assert.Equal(DocumentStatus.Failed, repository.Document!.Status);
    }

    [Fact]
    public async Task AnalyzeAsync_StopsAfterOneEvidenceRetry()
    {
        var invalidJson = AiJson.Replace(
            "P1-L1",
            "P9-L9");
        var repository = new FakeDocumentRepository();
        var openRouter = new FakeOpenRouterService();
        openRouter.Responses.Enqueue(invalidJson);
        openRouter.Responses.Enqueue(invalidJson);
        var service = CreateService(repository, openRouter);

        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.AnalyzeAsync(CreatePdf(), CancellationToken.None));

        Assert.Equal("invalid_ai_evidence", exception.Code);
        Assert.Equal(2, openRouter.CallCount);
        Assert.Equal(DocumentStatus.Failed, repository.Document!.Status);
    }

    [Fact]
    public async Task ConfirmAsync_StoresEditedJsonSeparately()
    {
        var repository = new FakeDocumentRepository();
        var service = CreateService(repository, new FakeOpenRouterService { Json = AiJson });
        var analyzed = await service.AnalyzeAsync(CreatePdf(), CancellationToken.None);
        var originalJson = repository.Document!.AnalysisJson;
        var edited = analyzed.Analysis with { Topic = "Chủ đề đã chỉnh sửa" };

        var confirmed = await service.ConfirmAsync(
            analyzed.DocumentId,
            edited,
            CancellationToken.None);

        Assert.Equal(DocumentStatus.Confirmed, repository.Document.Status);
        Assert.Equal(originalJson, repository.Document.AnalysisJson);
        Assert.Contains("Chủ đề đã chỉnh sửa", repository.Document.ConfirmedAnalysisJson);
        Assert.Equal("Chủ đề đã chỉnh sửa", confirmed.Analysis.Topic);
    }

    private static DocumentAnalysisService CreateService(
        FakeDocumentRepository repository,
        FakeOpenRouterService openRouter)
    {
        return new DocumentAnalysisService(
            new FakeFileStorageService(),
            new FakeExtractionService(),
            new FakeCleaningService(),
            openRouter,
            new AnalysisResponseValidator(),
            repository);
    }

    private static IFormFile CreatePdf()
    {
        var bytes = Encoding.UTF8.GetBytes("pdf");
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", "notice.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf",
        };
    }

    private sealed class FakeFileStorageService : IFileStorageService
    {
        public Task<StoredFile> SavePdfAsync(
            IFormFile? file,
            CancellationToken cancellationToken) =>
            Task.FromResult(new StoredFile("notice.pdf", "stored.pdf", "application/pdf", 3));

        public Task DeleteIfExistsAsync(
            string storedFileName,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public string GetAbsolutePath(string storedFileName) => "stored.pdf";
    }

    private sealed class FakeExtractionService : IPdfTextExtractionService
    {
        public IReadOnlyList<PdfPageText> Extract(string absolutePath) =>
        [
            new(1, "raw source", string.Empty, PageExtractionStatus.Success, null),
        ];
    }

    private sealed class FakeCleaningService : IPdfTextCleaningService
    {
        public IReadOnlyList<PdfPageText> Clean(IReadOnlyList<PdfPageText> pages) =>
        [
            pages[0] with { CleanedText = "Không lái xe sau khi uống rượu bia." },
        ];
    }

    private sealed class FakeOpenRouterService : IOpenRouterAnalysisService
    {
        public string Json { get; init; } = string.Empty;
        public Exception? Exception { get; init; }
        public Action? BeforeReturn { get; init; }
        public Queue<string> Responses { get; } = new();
        public List<string?> RetryInstructions { get; } = [];
        public int CallCount => RetryInstructions.Count;

        public Task<string> AnalyzeAsync(
            IReadOnlyList<PdfPageText> pages,
            CancellationToken cancellationToken,
            string? retryInstruction = null)
        {
            RetryInstructions.Add(retryInstruction);
            BeforeReturn?.Invoke();
            if (Exception is not null)
            {
                return Task.FromException<string>(Exception);
            }

            return Task.FromResult(
                Responses.Count > 0 ? Responses.Dequeue() : Json);
        }
    }

    private sealed class FakeDocumentRepository : IDocumentRepository
    {
        public Document? Document { get; private set; }
        public IReadOnlyList<DocumentPage> Pages { get; private set; } = [];

        public Task AddAsync(
            Document document,
            IReadOnlyList<DocumentPage> pages,
            CancellationToken cancellationToken)
        {
            Document = document;
            Pages = pages;
            foreach (var page in pages)
            {
                document.Pages.Add(page);
            }
            return Task.CompletedTask;
        }

        public Task<Document?> FindWithPagesAsync(
            Guid id,
            CancellationToken cancellationToken) =>
            Task.FromResult(Document?.Id == id ? Document : null);

        public Task SaveChangesAsync(CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
