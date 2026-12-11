using ClaimsWorkbench.Api.Exceptions;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.IServices;
using ClaimsWorkbench.Api.OutputData;
using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

[ApiController]
[Route("api/claims/{claimId}/files")]
public class ClaimFilesController(IClaimFileService fileService) : ControllerBase
{
    // Leaves room for multipart overhead on top of the largest allowed file.
    private const long RequestLimitBytes = ClaimFileService.MaxFileBytes + 1024 * 1024;

    [HttpGet]
    public async Task<ActionResult<List<ClaimFileResponse>>> GetFiles(string claimId, CancellationToken cancellationToken)
    {
        var files = await fileService.GetFiles(claimId, cancellationToken);
        return files is null ? NotFound() : Ok(files);
    }

    [HttpPost]
    [RequestSizeLimit(RequestLimitBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = RequestLimitBytes)]
    public async Task<ActionResult<ClaimFileResponse>> UploadFile(string claimId, IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return Problem(detail: "Choose a file to upload.", statusCode: StatusCodes.Status400BadRequest);
        }

        try
        {
            await using var content = file.OpenReadStream();
            var upload = new FileUpload
            {
                FileName = file.FileName,
                ContentType = file.ContentType,
                Length = file.Length,
                Content = content,
            };
            var saved = await fileService.UploadFile(claimId, upload, cancellationToken);
            return saved is null
                ? NotFound()
                : CreatedAtAction(nameof(GetFileContent), new { claimId, fileId = saved.Id }, saved);
        }
        catch (ClaimValidationException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    // Images open inline in the browser; pass ?download=true to save the file instead.
    [HttpGet("{fileId}/content")]
    public async Task<IActionResult> GetFileContent(string claimId, string fileId, [FromQuery] bool download,
        CancellationToken cancellationToken)
    {
        var opened = await fileService.OpenFile(claimId, fileId, cancellationToken);
        if (opened is null)
        {
            return NotFound();
        }

        var (file, content) = opened.Value;
        return download ? File(content, file.MimeType, file.Name) : File(content, file.MimeType);
    }
}
