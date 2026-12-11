using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Exceptions;
using ClaimsWorkbench.Api.FileStorage;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.IRepositoryService;
using ClaimsWorkbench.Api.IServices;
using ClaimsWorkbench.Api.OutputData;

namespace ClaimsWorkbench.Api.Services;

public class ClaimFileService(
    IClaimRepositoryService claimRepository,
    IClaimFileRepositoryService fileRepository,
    IFileStorage storage,
    ILogger<ClaimFileService> logger) : IClaimFileService
{
    public const long MaxFileBytes = 10 * 1024 * 1024;

    // SVG is left out on purpose: it can carry script and would be served from our own origin.
    private static readonly Dictionary<string, string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp",
        ["image/gif"] = ".gif",
        ["application/pdf"] = ".pdf",
    };

    public async Task<List<ClaimFileResponse>?> GetFiles(string claimId, CancellationToken cancellationToken = default)
    {
        if (await claimRepository.GetClaimById(claimId, cancellationToken) is null)
        {
            return null;
        }

        var files = await fileRepository.GetFiles(claimId, cancellationToken);
        return files.Select(ClaimFileResponse.From).ToList();
    }

    public async Task<ClaimFileResponse?> UploadFile(string claimId, FileUpload upload,
        CancellationToken cancellationToken = default)
    {
        var claim = await claimRepository.GetClaimById(claimId, cancellationToken);
        if (claim is null)
        {
            return null;
        }

        if (upload.Length == 0)
        {
            throw new ClaimValidationException("The file is empty.");
        }

        if (upload.Length > MaxFileBytes)
        {
            throw new ClaimValidationException($"Files can be at most {MaxFileBytes / (1024 * 1024)} MB.");
        }

        if (!AllowedTypes.TryGetValue(upload.ContentType, out var extension))
        {
            throw new ClaimValidationException("Only JPEG, PNG, WebP, GIF images and PDF files can be uploaded.");
        }

        var fileId = Guid.NewGuid().ToString();
        var file = new ClaimFile
        {
            Id = fileId,
            ClaimId = claimId,
            Name = Path.GetFileName(upload.FileName),
            Path = Path.Combine(claimId, fileId + extension),
            MimeType = upload.ContentType.ToLowerInvariant(),
            SizeBytes = upload.Length,
            UploadedBy = claim.AssignedAdjusterId,
            UploadedAt = DateTime.UtcNow,
        };

        // Write the bytes first, then the database row. If the row fails, remove the bytes again,
        // so there is never a stored file without a record or a record without a file.
        await storage.SaveAsync(file.Path, upload.Content, cancellationToken);
        try
        {
            var uploadEvent = ClaimEventFactory.Create(claimId, ClaimEventType.FileUploaded,
                $"Uploaded {file.Name}", claim.AssignedAdjusterId, toValue: file.Id);
            await fileRepository.AddFile(file, uploadEvent, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Saving file record failed for claim {ClaimId}; removing stored file {Path}", claimId, file.Path);
            storage.Delete(file.Path);
            throw;
        }

        return ClaimFileResponse.From(file);
    }

    public async Task<(ClaimFile File, Stream Content)?> OpenFile(string claimId, string fileId,
        CancellationToken cancellationToken = default)
    {
        var file = await fileRepository.GetFile(claimId, fileId, cancellationToken);
        if (file is null)
        {
            return null;
        }

        var content = storage.OpenRead(file.Path);
        if (content is null)
        {
            logger.LogWarning("File record {FileId} exists but its content is missing at {Path}", file.Id, file.Path);
            return null;
        }

        return (file, content);
    }
}
