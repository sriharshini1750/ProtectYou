using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.OutputData;

namespace ClaimsWorkbench.Api.IServices;

public interface IClaimService
{
    public Task<PagedResult<Claim>> GetClaimsByAdjusterId(string adjusterId, ClaimQuery claimQuery, CancellationToken cancellationToken = default);
    public Task<Claim?> GetClaimById(string claimId, CancellationToken cancellationToken = default);
    public Task<Claim?> UpdateClaimAsync(string claimId, ClaimsInput claim, CancellationToken cancellationToken = default);
    public Task<List<ClaimEvent>?> GetClaimEvents(string claimId, CancellationToken cancellationToken = default);
    public Task<CaseloadSummary> GetCaseloadSummary(string adjusterId, CancellationToken cancellationToken = default);
}
