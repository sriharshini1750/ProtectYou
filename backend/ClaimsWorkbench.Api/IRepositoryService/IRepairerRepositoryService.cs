using ClaimsWorkbench.Api.Data;

namespace ClaimsWorkbench.Api.IRepositoryService;

public interface IRepairerRepositoryService
{
    Task<List<Repairer>> GetRepairers(ClaimType? type, CancellationToken cancellationToken = default);
    Task<Repairer?> GetRepairerById(string repairerId, CancellationToken cancellationToken = default);
}
