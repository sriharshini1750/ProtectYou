using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.IRepositoryService;

namespace ClaimsWorkbench.Api.SqlRepository;

public class SqlClaimRepositoryService : IClaimRepositoryService
{
    public Task<List<Claim>> GetClaimsByAdjusterId(string adjusterId, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<Claim?> GetClaimById(string claimId, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<Claim?> UpdateClaimAsync(Claim claim, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
