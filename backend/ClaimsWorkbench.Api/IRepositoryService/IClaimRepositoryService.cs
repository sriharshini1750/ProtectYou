using ClaimsWorkbench.Api.Data;
namespace ClaimsWorkbench.Api.IRepositoryService;

public interface IClaimRepositoryService
{
    public Task<List<Claim>> GetClaimsByAdjusterId(string adjusterId,CancellationToken cancellationToken = default);
    public Task<Claim?> GetClaimById(string claimId, CancellationToken cancellationToken = default);
    public Task<Claim?> UpdateClaimAsync(Claim claim, CancellationToken cancellationToken = default);
}
