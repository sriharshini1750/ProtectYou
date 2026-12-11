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

    // Outstanding liability: every claim not revoked. Approved claims still count because
    // approval is not payment; there is no Paid status yet.
    public async Task<CaseloadSummary> GetCaseloadSummary(string adjusterId, CancellationToken cancellationToken = default)
    {
        var rows = await _claimRepository.GetSummaryRows(adjusterId, cancellationToken);
        var open = rows.Where(r => r.Status != ClaimStatus.Revoked).ToList();

        return new CaseloadSummary
        {
            TotalClaims = rows.Count,
            OpenClaims = open.Count,
            HighPriorityOpen = open.Count(r => r.Priority == ClaimPriority.High),
            OpenWithoutEstimate = open.Count(r => r.EstimatedAmount is null),
            // Totals stay per currency: adding rupees to pounds would be meaningless.
            Exposure = open
                .Where(r => r.EstimatedAmount is not null)
                .GroupBy(r => r.Currency ?? string.Empty)
                .Select(g => new CurrencyExposure { Currency = g.Key, Amount = g.Sum(r => r.EstimatedAmount!.Value), Claims = g.Count() })
                .OrderByDescending(e => e.Amount)
                .ToList(),
            ByStatus = Enum.GetValues<ClaimStatus>()
                .Select(status => new StatusCount { Status = status, Count = rows.Count(r => r.Status == status) })
                .ToList(),
        };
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

        var newRepairer = string.IsNullOrWhiteSpace(claim.RepairerId)
            ? null
            : await _repairerRepository.GetRepairerById(claim.RepairerId, cancellationToken);
        ValidateUpdate(existing, claim, newRepairer);

        var events = DescribeChanges(existing, claim, newRepairer);

        if (claim.Status.HasValue) existing.Status = claim.Status.Value;
        if (claim.Priority.HasValue) existing.Priority = claim.Priority.Value;
        if (claim.ClaimantName is not null) existing.ClaimantName = claim.ClaimantName.Trim();
        if (claim.ClaimantEmail is not null) existing.ClaimantEmail = claim.ClaimantEmail;
        if (claim.Description is not null) existing.Description = claim.Description;
        if (claim.EstimatedAmount.HasValue) existing.EstimatedAmount = claim.EstimatedAmount;
        if (newRepairer is not null) existing.RepairerId = newRepairer.Id;
        existing.UpdatedAt = DateTime.UtcNow;

        return await _claimRepository.UpdateClaimAsync(existing, events, cancellationToken);
    }

    public async Task<List<ClaimEvent>?> GetClaimEvents(string claimId, CancellationToken cancellationToken = default)
    {
        var claim = await _claimRepository.GetClaimById(claimId, cancellationToken);
        if (claim is null)
        {
            return null;
        }

        return await _claimRepository.GetClaimEvents(claimId, cancellationToken);
    }

    // Compares the stored claim with the request before it is applied. Description edits are left out:
    // they autosave as the adjuster types and would flood the history.
    private static List<ClaimEvent> DescribeChanges(Claim existing, ClaimsInput claim, Repairer? newRepairer)
    {
        var actor = existing.AssignedAdjusterId;
        var events = new List<ClaimEvent>();

        if (claim.Status.HasValue && claim.Status.Value != existing.Status)
        {
            var from = ClaimEventFactory.Humanize(existing.Status);
            var to = ClaimEventFactory.Humanize(claim.Status.Value);
            events.Add(ClaimEventFactory.Create(existing.Id, ClaimEventType.StatusChanged,
                $"Status changed from {from} to {to}", actor, existing.Status.ToString(), claim.Status.Value.ToString()));
        }

        if (claim.Priority.HasValue && claim.Priority.Value != existing.Priority)
        {
            events.Add(ClaimEventFactory.Create(existing.Id, ClaimEventType.PriorityChanged,
                $"Priority changed from {existing.Priority} to {claim.Priority.Value}", actor,
                existing.Priority.ToString(), claim.Priority.Value.ToString()));
        }

        if (newRepairer is not null && newRepairer.Id != existing.RepairerId)
        {
            events.Add(ClaimEventFactory.Create(existing.Id, ClaimEventType.RepairerAssigned,
                $"Repairer set to {newRepairer.Name}", actor, existing.RepairerId, newRepairer.Id));
        }

        if (claim.EstimatedAmount.HasValue && claim.EstimatedAmount != existing.EstimatedAmount)
        {
            var from = ClaimEventFactory.Money(existing.EstimatedAmount, existing.Currency);
            var to = ClaimEventFactory.Money(claim.EstimatedAmount, existing.Currency);
            events.Add(ClaimEventFactory.Create(existing.Id, ClaimEventType.EstimateChanged,
                $"Estimate changed from {from} to {to}", actor, from, to));
        }

        var nameChanged = claim.ClaimantName is not null && claim.ClaimantName.Trim() != existing.ClaimantName;
        var emailChanged = claim.ClaimantEmail is not null && claim.ClaimantEmail != (existing.ClaimantEmail ?? string.Empty);
        if (nameChanged || emailChanged)
        {
            events.Add(ClaimEventFactory.Create(existing.Id, ClaimEventType.ClaimantUpdated,
                "Claimant details updated", actor));
        }

        return events;
    }

    private static void ValidateUpdate(Claim existing, ClaimsInput claim, Repairer? newRepairer)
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
            if (newRepairer is null)
            {
                throw new ClaimValidationException($"Repairer '{claim.RepairerId}' does not exist.");
            }

            if (newRepairer.Type != existing.Type)
            {
                throw new ClaimValidationException(
                    $"{newRepairer.Name} handles {newRepairer.Type} claims, but this is a {existing.Type} claim.");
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
