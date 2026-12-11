using ClaimsWorkbench.Api.Data;

namespace ClaimsWorkbench.Api.IServices;

public interface IRepairerService
{
    Task<List<Repairer>> GetRepairers(ClaimType? type, CancellationToken cancellationToken = default);
}
