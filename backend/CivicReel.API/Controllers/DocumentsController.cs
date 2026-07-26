using CivicReel.API.DTOs;
using CivicReel.API.DTOs.Analysis;
using CivicReel.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace CivicReel.API.Controllers;

[ApiController]
[Route("api/documents")]
public sealed class DocumentsController(IDocumentAnalysisService analysisService)
    : ControllerBase
{
    [HttpPost("analyze")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<AnalyzeDocumentResponse>> Analyze(
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken)
    {
        var response = await analysisService.AnalyzeAsync(file, cancellationToken);
        return Ok(response);
    }

    [HttpPut("{id:guid}/confirmation")]
    public async Task<ActionResult<ConfirmAnalysisResponse>> Confirm(
        Guid id,
        [FromBody] DocumentAnalysisResult analysis,
        CancellationToken cancellationToken)
    {
        var response = await analysisService.ConfirmAsync(
            id,
            analysis,
            cancellationToken);
        return Ok(response);
    }
}
