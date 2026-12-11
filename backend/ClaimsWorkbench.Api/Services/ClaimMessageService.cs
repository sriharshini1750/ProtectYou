using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Exceptions;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.IRepositoryService;
using ClaimsWorkbench.Api.IServices;

namespace ClaimsWorkbench.Api.Services;

public class ClaimMessageService(
    IClaimRepositoryService claimRepository,
    IRepairerRepositoryService repairerRepository,
    IClaimMessageRepositoryService messageRepository) : IClaimMessageService
{
    private const int MaxMessageLength = 2000;

    public async Task<List<ClaimMessage>?> GetMessages(string claimId, CancellationToken cancellationToken = default)
    {
        if (await claimRepository.GetClaimById(claimId, cancellationToken) is null)
        {
            return null;
        }

        return await messageRepository.GetMessages(claimId, cancellationToken);
    }

    // Saving is synchronous; delivering to the repairer (email, portal) would be an async step
    // fed from an outbox, so a slow mail server never blocks the adjuster.
    public async Task<ClaimMessage?> AddMessage(string claimId, MessageInput input,
        CancellationToken cancellationToken = default)
    {
        var claim = await claimRepository.GetClaimById(claimId, cancellationToken);
        if (claim is null)
        {
            return null;
        }

        var body = input.Body?.Trim();
        if (string.IsNullOrEmpty(body))
        {
            throw new ClaimValidationException("Write a message first.");
        }

        if (body.Length > MaxMessageLength)
        {
            throw new ClaimValidationException($"Messages can be at most {MaxMessageLength} characters.");
        }

        if (string.IsNullOrWhiteSpace(claim.RepairerId))
        {
            throw new ClaimValidationException("Assign a repairer before messaging.");
        }

        var repairer = await repairerRepository.GetRepairerById(claim.RepairerId, cancellationToken);
        var repairerName = repairer?.Name ?? claim.RepairerId;
        var sent = input.Direction == MessageDirection.ToRepairer;

        var message = new ClaimMessage
        {
            Id = Guid.NewGuid().ToString(),
            ClaimId = claimId,
            RepairerId = claim.RepairerId,
            Direction = input.Direction,
            Body = body,
            SentBy = sent ? claim.AssignedAdjusterId : repairerName,
            SentAt = DateTime.UtcNow,
        };
        var messageEvent = ClaimEventFactory.Create(claimId,
            sent ? ClaimEventType.MessageSent : ClaimEventType.MessageReceived,
            sent ? $"Message sent to {repairerName}" : $"Reply recorded from {repairerName}",
            claim.AssignedAdjusterId, toValue: message.Id);

        await messageRepository.AddMessage(message, messageEvent, cancellationToken);
        return message;
    }
}
