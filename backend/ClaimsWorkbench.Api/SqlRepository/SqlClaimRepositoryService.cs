using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.IRepositoryService;
using ClaimsWorkbench.Api.OutputData;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.SqlRepository;

public class SqlClaimRepositoryService(ClaimsDbContext db) : IClaimRepositoryService
{
    public async Task<PagedResult<Claim>> GetClaimsByAdjusterId(string adjusterId, ClaimQuery claimQuery,
        CancellationToken cancellationToken = default)
    {
        var query = db.Claims.AsNoTracking().Where(clm => clm.AssignedAdjusterId == adjusterId);

        if (!string.IsNullOrWhiteSpace(claimQuery.Search))
        {
            // SQLite LIKE is case-insensitive for ASCII, so "clm-10" matches "CLM-1001".
            var pattern = $"%{claimQuery.Search.Trim()}%";
            query = query.Where(clm =>
                EF.Functions.Like(clm.ClaimNumber, pattern) || EF.Functions.Like(clm.ClaimantName, pattern));
        }

        if (claimQuery.Status != null)
        {
            query = query.Where(clm => clm.Status == claimQuery.Status);
        }

        if (claimQuery.Priority != null)
        {
            query = query.Where(clm => clm.Priority == claimQuery.Priority);
        }

        if (claimQuery.Type != null)
        {
            query = query.Where(clm => clm.Type == claimQuery.Type);
        }

        if (!string.IsNullOrWhiteSpace(claimQuery.Market))
        {
            var market = claimQuery.Market.Trim().ToUpper();
            query = query.Where(clm => clm.Market == market);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await ApplySorting(query, claimQuery)
            .Skip((claimQuery.Page - 1) * claimQuery.PageSize)
            .Take(claimQuery.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Claim>
        {
            Items = items,
            Page = claimQuery.Page,
            PageSize = claimQuery.PageSize,
            TotalCount = totalCount,
        };
    }

    public async Task<List<(ClaimStatus Status, ClaimPriority Priority, string? Currency, decimal? EstimatedAmount)>>
        GetSummaryRows(string adjusterId, CancellationToken cancellationToken = default)
    {
        // SQLite cannot SUM decimals in the database, so the small projection is totalled in the service.
        var rows = await db.Claims
            .AsNoTracking()
            .Where(c => c.AssignedAdjusterId == adjusterId)
            .Select(c => new { c.Status, c.Priority, c.Currency, c.EstimatedAmount })
            .ToListAsync(cancellationToken);
        return rows.Select(r => (r.Status, r.Priority, r.Currency, r.EstimatedAmount)).ToList();
    }

    public Task<Claim?> GetClaimById(string claimId, CancellationToken cancellationToken = default)
        => db.Claims.FirstOrDefaultAsync(c => c.Id == claimId, cancellationToken);

    public async Task<Claim?> UpdateClaimAsync(Claim claim, IEnumerable<ClaimEvent> events,
        CancellationToken cancellationToken = default)
    {
        db.Claims.Update(claim);
        db.Events.AddRange(events);
        // One SaveChanges runs in one transaction: the claim and its events commit or fail together.
        await db.SaveChangesAsync(cancellationToken);
        return claim;
    }

    public Task<List<ClaimEvent>> GetClaimEvents(string claimId, CancellationToken cancellationToken = default)
        => db.Events
            .AsNoTracking()
            .Where(ev => ev.ClaimId == claimId)
            .OrderByDescending(ev => ev.OccurredAt)
            .ToListAsync(cancellationToken);

    private static IQueryable<Claim> ApplySorting(IQueryable<Claim> query, ClaimQuery claimQuery)
    {
        var descending = claimQuery.Descending;

        var ordered = claimQuery.SortBy switch
        {
            ClaimSortBy.CreatedAt => descending
                ? query.OrderByDescending(clm => clm.CreatedAt)
                : query.OrderBy(clm => clm.CreatedAt),
            ClaimSortBy.IncidentDate => descending
                ? query.OrderByDescending(clm => clm.IncidentDate)
                : query.OrderBy(clm => clm.IncidentDate),
            ClaimSortBy.ClaimNumber => descending
                ? query.OrderByDescending(clm => clm.ClaimNumber)
                : query.OrderBy(clm => clm.ClaimNumber),
            // Priority is stored as text, so sort by its rank rather than alphabetically.
            ClaimSortBy.Priority => descending
                ? query.OrderByDescending(clm => clm.Priority == ClaimPriority.High ? 2 : clm.Priority == ClaimPriority.Medium ? 1 : 0)
                : query.OrderBy(clm => clm.Priority == ClaimPriority.High ? 2 : clm.Priority == ClaimPriority.Medium ? 1 : 0),
            _ => descending
                ? query.OrderByDescending(clm => clm.UpdatedAt)
                : query.OrderBy(clm => clm.UpdatedAt),
        };

        // Tie-breaker keeps page boundaries stable when sort values are equal.
        return ordered.ThenBy(clm => clm.Id);
    }
}
