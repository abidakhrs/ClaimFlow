using ClaimFlow.Api.Models.DTOs;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

[ApiController]
[Route("api/claims/{claimId:int}/documents")]
[Authorize]
public class DocumentsController : ControllerBase
{
    private readonly IDocumentService _documents;

    public DocumentsController(IDocumentService documents)
    {
        _documents = documents;
    }

    [HttpPost]
    [RequestSizeLimit(15 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload(int claimId, [FromForm] UploadDocumentRequest request, CancellationToken cancellationToken)
    {
        if (request.File is null)
        {
            return BadRequest(new { error = "validation_failed", message = "A file is required." });
        }

        var document = await _documents.UploadAsync(claimId, request.File, cancellationToken);
        return Ok(document);
    }

    [HttpGet("{documentId:int}")]
    public async Task<IActionResult> Download(int claimId, int documentId, CancellationToken cancellationToken)
    {
        var (stream, fileName, contentType) = await _documents.DownloadAsync(claimId, documentId, cancellationToken);
        return File(stream, contentType, fileName, enableRangeProcessing: false);
    }
}
