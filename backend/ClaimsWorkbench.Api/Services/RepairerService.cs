using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.IRepositoryService;
using ClaimsWorkbench.Api.IServices;

namespace ClaimsWorkbench.Api.Services;

public class RepairerService(IRepairerRepositoryService repairerRepository) : IRepairerService
{
    public Task<List<Repairer>> GetRepairers(ClaimType? type, CancellationToken cancellationToken = default)
        => repairerRepository.GetRepairers(type, cancellationToken);
}
