using ClaimsWorkbench.Api.Data;

namespace ClaimsWorkbench.Api.InputData;

public class ClaimsInput
{
    public ClaimStatus? Status { get; set; }
    public ClaimPriority? Priority { get; set; }
    public  string? ClaimantName { get; set; }
    public string? ClaimantEmail { get; set; }
    public string? Description { get; set; }
    public decimal? EstimatedAmount { get; set; }
    public string? RepairerId { get; set; }

}
