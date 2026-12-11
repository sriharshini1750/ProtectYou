using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.IRepositoryService;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.SqlRepository;

public class SqlClaimMessageRepositoryService(ClaimsDbContext db) : IClaimMessageRepositoryService
{
    public Task<List<ClaimMessage>> GetMessages(string claimId, CancellationToken cancellationToken = default)
        => db.Messages
            .AsNoTracking()
            .Where(m => m.ClaimId == claimId)
            .OrderBy(m => m.SentAt)
            .ToListAsync(cancellationToken);

    public async Task AddMessage(ClaimMessage message, ClaimEvent messageEvent, CancellationToken cancellationToken = default)
    {
        db.Messages.Add(message);
        db.Events.Add(messageEvent);
        await db.SaveChangesAsync(cancellationToken);
    }
}
