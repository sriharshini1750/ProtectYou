using System.ComponentModel.DataAnnotations;
using ClaimsWorkbench.Api.Data;

namespace ClaimsWorkbench.Api.InputData;

public class ClaimQuery
{
    // Matches claim number or claimant name.
    public string? Search { get; set; }
    public ClaimStatus? Status { get; set; }
    public ClaimPriority? Priority { get; set; }
    public ClaimType? Type { get; set; }
    public string? Market { get; set; }

    public ClaimSortBy SortBy { get; set; } = ClaimSortBy.UpdatedAt;
    public bool Descending { get; set; } = true;

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}
