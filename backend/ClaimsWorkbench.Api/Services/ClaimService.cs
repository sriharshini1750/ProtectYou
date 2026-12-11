using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.IRepositoryService;
using ClaimsWorkbench.Api.IServices;
using ClaimsWorkbench.Api.OutputData;

namespace ClaimsWorkbench.Api.Services;

public class ClaimService : IClaimService
{
    private readonly IClaimRepositoryService _claimRepository;
    public ClaimService(IClaimRepositoryService claimRepository){
        this._claimRepository = claimRepository;
    }

    public async Task<PagedResult<Claim>> GetClaimsByAdjusterId(string adjusterId, ClaimQuery claimQuery,
        CancellationToken cancellationToken = default)
    {
        return await _claimRepository.GetClaimsByAdjusterId(adjusterId, claimQuery, cancellationToken);
    }

    public async Task<Claim?> GetClaimById(string claimId, CancellationToken cancellationToken = default){
        return await _claimRepository.GetClaimById(claimId, cancellationToken);
    }

    public async Task<Claim?> UpdateClaimAsync(string claimId, ClaimsInput claim, CancellationToken cancellationToken = default)
    {
        var existing = await _claimRepository.GetClaimById(claimId, cancellationToken);
        if (existing is null)
        {
            return null;
        }

        if (claim.Status.HasValue) existing.Status = claim.Status.Value;
        if (claim.Priority.HasValue) existing.Priority = claim.Priority.Value;
        if (claim.ClaimantName is not null) existing.ClaimantName = claim.ClaimantName;
        if (claim.ClaimantEmail is not null) existing.ClaimantEmail = claim.ClaimantEmail;
        if (claim.Description is not null) existing.Description = claim.Description;
        if (claim.EstimatedAmount.HasValue) existing.EstimatedAmount = claim.EstimatedAmount;
        if (claim.RepairerId is not null) existing.RepairerId = claim.RepairerId;
        existing.UpdatedAt = DateTime.UtcNow;

        return await _claimRepository.UpdateClaimAsync(existing, cancellationToken);
    }
}
