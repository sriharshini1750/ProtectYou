using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.OutputData;

namespace ClaimsWorkbench.Api.IServices;

public interface IClaimFileService
{
    Task<List<ClaimFileResponse>?> GetFiles(string claimId, CancellationToken cancellationToken = default);
    Task<ClaimFileResponse?> UploadFile(string claimId, FileUpload upload, CancellationToken cancellationToken = default);
    Task<(ClaimFile File, Stream Content)?> OpenFile(string claimId, string fileId, CancellationToken cancellationToken = default);
}
