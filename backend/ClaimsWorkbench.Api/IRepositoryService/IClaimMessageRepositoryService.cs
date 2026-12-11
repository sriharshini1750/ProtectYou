using ClaimsWorkbench.Api.Data;

namespace ClaimsWorkbench.Api.IRepositoryService;

public interface IClaimMessageRepositoryService
{
    Task<List<ClaimMessage>> GetMessages(string claimId, CancellationToken cancellationToken = default);
    Task AddMessage(ClaimMessage message, ClaimEvent messageEvent, CancellationToken cancellationToken = default);
}
