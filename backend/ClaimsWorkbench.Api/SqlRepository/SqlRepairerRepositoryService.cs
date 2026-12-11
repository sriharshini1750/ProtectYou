using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.IRepositoryService;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.SqlRepository;

public class SqlRepairerRepositoryService(ClaimsDbContext db) : IRepairerRepositoryService
{
    public Task<List<Repairer>> GetRepairers(ClaimType? type, CancellationToken cancellationToken = default)
    {
        var query = db.Repairers.AsNoTracking();
        if (type != null)
        {
            query = query.Where(r => r.Type == type);
        }

        return query.OrderBy(r => r.Name).ToListAsync(cancellationToken);
    }

    public Task<Repairer?> GetRepairerById(string repairerId, CancellationToken cancellationToken = default)
        => db.Repairers.AsNoTracking().FirstOrDefaultAsync(r => r.Id == repairerId, cancellationToken);
}
