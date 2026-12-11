using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.InputData;

namespace ClaimsWorkbench.Api.IServices;

public interface IClaimMessageService
{
    Task<List<ClaimMessage>?> GetMessages(string claimId, CancellationToken cancellationToken = default);
    Task<ClaimMessage?> AddMessage(string claimId, MessageInput input, CancellationToken cancellationToken = default);
}
