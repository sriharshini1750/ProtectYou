using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.IRepositoryService;
using ClaimsWorkbench.Api.IServices;

namespace ClaimsWorkbench.Api.Services;

public class ClaimService(IClaimRepositoryService claimRepository) : IClaimService
{
    public Task<List<Claim>> GetClaimsByAdjusterId(string adjusterId, CancellationToken cancellationToken = default)
        => claimRepository.GetClaimsByAdjusterId(adjusterId, cancellationToken);

    public Task<Claim?> GetClaimById(string claimId, CancellationToken cancellationToken = default)
        => claimRepository.GetClaimById(claimId, cancellationToken);

    public async Task<Claim?> UpdateClaimAsync(string claimId, ClaimsInput claim, CancellationToken cancellationToken = default)
    {
        var existing = await claimRepository.GetClaimById(claimId, cancellationToken);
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

        return await claimRepository.UpdateClaimAsync(existing, cancellationToken);
    }
}
