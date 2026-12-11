using ClaimsWorkbench.Api.Data;

namespace ClaimsWorkbench.Tests;

public static class TestClaims
{
    public const string AdjusterId = "1750";
    public const string MotorRepairerId = "r1";
    public const string PropertyRepairerId = "r2";

    public static Claim Claim(ClaimStatus status = ClaimStatus.New, ClaimType type = ClaimType.Motor,
        string? repairerId = null, string id = "c01") => new()
    {
        Id = id,
        ClaimNumber = "CLM-1001",
        Type = type,
        Status = status,
        Priority = ClaimPriority.Medium,
        Market = "IN",
        Currency = "INR",
        PolicyNumber = "POL-M-5001",
        ClaimantName = "Ravi Kumar",
        ClaimantEmail = "ravi.kumar@example.com",
        IncidentDate = new DateTime(2026, 11, 2),
        Description = "Rear-end collision",
        EstimatedAmount = 45000m,
        AssignedAdjusterId = AdjusterId,
        RepairerId = repairerId,
        CreatedAt = new DateTime(2026, 11, 3, 9, 0, 0, DateTimeKind.Utc),
        UpdatedAt = new DateTime(2026, 11, 3, 9, 0, 0, DateTimeKind.Utc),
    };

    public static Repairer Repairer(string id, ClaimType type) => new()
    {
        Id = id,
        Name = type == ClaimType.Motor ? "AutoFix Garage" : "HomeRestore Services",
        Type = type,
        Market = "IN",
    };
}
