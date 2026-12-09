namespace ClaimsWorkbench.Api.Data;

public class Claim
{
    public required string Id { get; set; }
    public required string ClaimNumber { get; set; }
    public ClaimType Type { get; set; }
    public ClaimStatus Status { get; set; }
    public ClaimPriority Priority { get; set; }
    public string? Market { get; set; }
    public string? Currency { get; set; }
    public string? PolicyNumber { get; set; }
    public required string ClaimantName { get; set; }
    public string? ClaimantEmail { get; set; }
    public DateTime IncidentDate { get; set; }
    public string? Description { get; set; }
    public decimal? EstimatedAmount { get; set; }

    public required string AssignedAdjusterId { get; set; }
    public string? RepairerId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
