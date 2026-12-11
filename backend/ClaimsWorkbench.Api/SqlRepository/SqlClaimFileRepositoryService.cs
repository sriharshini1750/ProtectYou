using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.IRepositoryService;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.SqlRepository;

public class SqlClaimFileRepositoryService(ClaimsDbContext db) : IClaimFileRepositoryService
{
    public Task<List<ClaimFile>> GetFiles(string claimId, CancellationToken cancellationToken = default)
        => db.Files
            .AsNoTracking()
            .Where(f => f.ClaimId == claimId)
            .OrderByDescending(f => f.UploadedAt)
            .ToListAsync(cancellationToken);

    public Task<ClaimFile?> GetFile(string claimId, string fileId, CancellationToken cancellationToken = default)
        => db.Files.AsNoTracking().FirstOrDefaultAsync(f => f.ClaimId == claimId && f.Id == fileId, cancellationToken);

    public async Task AddFile(ClaimFile file, ClaimEvent uploadEvent, CancellationToken cancellationToken = default)
    {
        db.Files.Add(file);
        db.Events.Add(uploadEvent);
        await db.SaveChangesAsync(cancellationToken);
    }
}
