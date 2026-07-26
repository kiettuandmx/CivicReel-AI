using System.Text;
using CivicReel.API.Controllers;
using CivicReel.API.DTOs;
using CivicReel.API.DTOs.Analysis;
using CivicReel.API.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CivicReel.API.Tests.Controllers;

public sealed class DocumentsControllerTests
{
    [Fact]
    public async Task Analyze_ReturnsServiceResponse()
    {
        var expected = new AnalyzeDocumentResponse(
            Guid.NewGuid(),
            "notice.pdf",
            1,
            Analysis());
        var service = new FakeDocumentAnalysisService { AnalyzeResponse = expected };
        var controller = new DocumentsController(service);
        var bytes = Encoding.UTF8.GetBytes("pdf");
        var file = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", "notice.pdf");

        var action = await controller.Analyze(file, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(action.Result);
        Assert.Same(expected, ok.Value);
    }

    [Fact]
    public async Task Confirm_ReturnsServiceResponse()
    {
        var id = Guid.NewGuid();
        var expected = new ConfirmAnalysisResponse(id, Analysis());
        var service = new FakeDocumentAnalysisService { ConfirmResponse = expected };
        var controller = new DocumentsController(service);

        var action = await controller.Confirm(id, Analysis(), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(action.Result);
        Assert.Same(expected, ok.Value);
    }

    private static DocumentAnalysisResult Analysis() => new(
        "topic",
        "objective",
        "primary",
        "secondary",
        "message",
        "action",
        [],
        [],
        []);

    private sealed class FakeDocumentAnalysisService : IDocumentAnalysisService
    {
        public AnalyzeDocumentResponse AnalyzeResponse { get; init; } = null!;
        public ConfirmAnalysisResponse ConfirmResponse { get; init; } = null!;

        public Task<AnalyzeDocumentResponse> AnalyzeAsync(
            IFormFile? file,
            CancellationToken cancellationToken) =>
            Task.FromResult(AnalyzeResponse);

        public Task<ConfirmAnalysisResponse> ConfirmAsync(
            Guid documentId,
            DocumentAnalysisResult analysis,
            CancellationToken cancellationToken) =>
            Task.FromResult(ConfirmResponse);
    }
}
