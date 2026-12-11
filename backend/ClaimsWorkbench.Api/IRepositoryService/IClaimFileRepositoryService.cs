using ClaimsWorkbench.Api.Data;

namespace ClaimsWorkbench.Api.IRepositoryService;

public interface IClaimFileRepositoryService
{
    Task<List<ClaimFile>> GetFiles(string claimId, CancellationToken cancellationToken = default);
    Task<ClaimFile?> GetFile(string claimId, string fileId, CancellationToken cancellationToken = default);
    Task AddFile(ClaimFile file, ClaimEvent uploadEvent, CancellationToken cancellationToken = default);
}
