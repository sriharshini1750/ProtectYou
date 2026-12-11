using ClaimsWorkbench.Api.Data;

namespace ClaimsWorkbench.Api.OutputData;

// What the API exposes about a file: no disk path, plus the URL to fetch its content.
public class ClaimFileResponse
{
    public required string Id { get; init; }
    public required string ClaimId { get; init; }
    public required string Name { get; init; }
    public required string MimeType { get; init; }
    public long SizeBytes { get; init; }
    public required string UploadedBy { get; init; }
    public DateTime UploadedAt { get; init; }
    public required string ContentUrl { get; init; }

    public static ClaimFileResponse From(ClaimFile file) => new()
    {
        Id = file.Id,
        ClaimId = file.ClaimId,
        Name = file.Name,
        MimeType = file.MimeType,
        SizeBytes = file.SizeBytes,
        UploadedBy = file.UploadedBy,
        UploadedAt = file.UploadedAt,
        ContentUrl = $"/api/claims/{file.ClaimId}/files/{file.Id}/content",
    };
}
