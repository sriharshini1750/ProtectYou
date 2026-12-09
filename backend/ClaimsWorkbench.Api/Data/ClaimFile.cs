namespace ClaimsWorkbench.Api.Data;

// Named ClaimFile to avoid clashing with System.IO.File.
public class ClaimFile
{
    public required string Id { get; set; }
    public required string ClaimId { get; set; }
    public required string Name { get; set; }
    public required string Path { get; set; }
    public required string MimeType { get; set; }
    public long SizeBytes { get; set; }
    public string? Category { get; set; }
    public required string UploadedBy { get; set; }
    public DateTime UploadedAt { get; set; }
}
