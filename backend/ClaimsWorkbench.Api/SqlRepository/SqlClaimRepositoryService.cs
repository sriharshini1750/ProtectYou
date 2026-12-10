using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.IRepositoryService;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.SqlRepository;

public class SqlClaimRepositoryService(ClaimsDbContext db) : IClaimRepositoryService
{
    public Task<List<Claim>> GetClaimsByAdjusterId(string adjusterId, CancellationToken cancellationToken = default)
        => db.Claims
            .AsNoTracking()
            .Where(c => c.AssignedAdjusterId == adjusterId)
            .ToListAsync(cancellationToken);

    public Task<Claim?> GetClaimById(string claimId, CancellationToken cancellationToken = default)
        => db.Claims.FirstOrDefaultAsync(c => c.Id == claimId, cancellationToken);

    public async Task<Claim?> UpdateClaimAsync(Claim claim, CancellationToken cancellationToken = default)
    {
        db.Claims.Update(claim);
        await db.SaveChangesAsync(cancellationToken);
        return claim;
    }
}
