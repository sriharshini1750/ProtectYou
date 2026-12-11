namespace ClaimsWorkbench.Api.InputData;

// Keeps HTTP types (IFormFile) out of the service layer.
public class FileUpload
{
    public required string FileName { get; init; }
    public required string ContentType { get; init; }
    public long Length { get; init; }
    public required Stream Content { get; init; }
}
