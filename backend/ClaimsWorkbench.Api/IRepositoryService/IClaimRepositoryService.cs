using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.OutputData;

namespace ClaimsWorkbench.Api.IRepositoryService;

public interface IClaimRepositoryService
{
    public Task<PagedResult<Claim>> GetClaimsByAdjusterId(string adjusterId, ClaimQuery claimQuery, CancellationToken cancellationToken = default);
    // Only the columns the caseload summary needs, for one adjuster.
    public Task<List<(ClaimStatus Status, ClaimPriority Priority, string? Currency, decimal? EstimatedAmount)>> GetSummaryRows(string adjusterId, CancellationToken cancellationToken = default);
    public Task<Claim?> GetClaimById(string claimId, CancellationToken cancellationToken = default);
    // Saves the claim and its new history events together, so one never lands without the other.
    public Task<Claim?> UpdateClaimAsync(Claim claim, IEnumerable<ClaimEvent> events, CancellationToken cancellationToken = default);
    public Task<List<ClaimEvent>> GetClaimEvents(string claimId, CancellationToken cancellationToken = default);
}
