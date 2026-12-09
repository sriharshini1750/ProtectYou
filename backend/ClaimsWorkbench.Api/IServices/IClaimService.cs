using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.InputData;

namespace ClaimsWorkbench.Api.IServices;

public interface IClaimService
{
    public Task<List<Claim>> GetClaimsByAdjusterId(string adjusterId, CancellationToken cancellationToken = default);
    public Task<Claim?> GetClaimById(string claimId, CancellationToken cancellationToken = default);
    public Task<Claim?> UpdateClaimAsync(string claimId, ClaimsInput claim, CancellationToken cancellationToken = default);
}
