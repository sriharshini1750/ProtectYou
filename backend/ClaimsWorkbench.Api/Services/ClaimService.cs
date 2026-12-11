using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Exceptions;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.IRepositoryService;
using ClaimsWorkbench.Api.IServices;
using ClaimsWorkbench.Api.OutputData;

namespace ClaimsWorkbench.Api.Services;

public class ClaimService : IClaimService
{
    // Revoked is final. Keeping the current status is always allowed, so saving other fields works.
    private static readonly Dictionary<ClaimStatus, ClaimStatus[]> AllowedTransitions = new()
    {
        [ClaimStatus.New] = [ClaimStatus.AssignedToRepairer, ClaimStatus.Revoked],
        [ClaimStatus.AssignedToRepairer] = [ClaimStatus.Approved, ClaimStatus.Revoked],
        [ClaimStatus.Approved] = [ClaimStatus.Revoked],
        [ClaimStatus.Revoked] = [],
    };

    private readonly IClaimRepositoryService _claimRepository;
    private readonly IRepairerRepositoryService _repairerRepository;
    public ClaimService(IClaimRepositoryService claimRepository, IRepairerRepositoryService repairerRepository){
        this._claimRepository = claimRepository;
        this._repairerRepository = repairerRepository;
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

        await ValidateUpdate(existing, claim, cancellationToken);

        if (claim.Status.HasValue) existing.Status = claim.Status.Value;
        if (claim.Priority.HasValue) existing.Priority = claim.Priority.Value;
        if (claim.ClaimantName is not null) existing.ClaimantName = claim.ClaimantName.Trim();
        if (claim.ClaimantEmail is not null) existing.ClaimantEmail = claim.ClaimantEmail;
        if (claim.Description is not null) existing.Description = claim.Description;
        if (claim.EstimatedAmount.HasValue) existing.EstimatedAmount = claim.EstimatedAmount;
        if (!string.IsNullOrWhiteSpace(claim.RepairerId)) existing.RepairerId = claim.RepairerId;
        existing.UpdatedAt = DateTime.UtcNow;

        return await _claimRepository.UpdateClaimAsync(existing, cancellationToken);
    }

    private async Task ValidateUpdate(Claim existing, ClaimsInput claim, CancellationToken cancellationToken)
    {
        if (claim.ClaimantName is not null && string.IsNullOrWhiteSpace(claim.ClaimantName))
        {
            throw new ClaimValidationException("Claimant name cannot be empty.");
        }

        if (claim.EstimatedAmount < 0)
        {
            throw new ClaimValidationException("Estimated amount cannot be negative.");
        }

        if (!string.IsNullOrWhiteSpace(claim.RepairerId))
        {
            var repairer = await _repairerRepository.GetRepairerById(claim.RepairerId, cancellationToken);
            if (repairer is null)
            {
                throw new ClaimValidationException($"Repairer '{claim.RepairerId}' does not exist.");
            }

            if (repairer.Type != existing.Type)
            {
                throw new ClaimValidationException(
                    $"{repairer.Name} handles {repairer.Type} claims, but this is a {existing.Type} claim.");
            }
        }

        var newStatus = claim.Status ?? existing.Status;
        if (newStatus != existing.Status && !AllowedTransitions[existing.Status].Contains(newStatus))
        {
            throw new ClaimValidationException($"A claim cannot move from {existing.Status} to {newStatus}.");
        }

        var repairerId = string.IsNullOrWhiteSpace(claim.RepairerId) ? existing.RepairerId : claim.RepairerId;
        if (newStatus == ClaimStatus.AssignedToRepairer && string.IsNullOrWhiteSpace(repairerId))
        {
            throw new ClaimValidationException("A repairer must be set before assigning the claim to a repairer.");
        }
    }
}
