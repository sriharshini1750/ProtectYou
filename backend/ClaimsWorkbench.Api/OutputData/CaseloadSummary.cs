using ClaimsWorkbench.Api.Data;

namespace ClaimsWorkbench.Api.OutputData;

public class CaseloadSummary
{
    public int TotalClaims { get; init; }
    public int OpenClaims { get; init; }
    public int HighPriorityOpen { get; init; }
    // Open claims with no estimate yet: the exposure total understates liability by these.
    public int OpenWithoutEstimate { get; init; }
    public required List<CurrencyExposure> Exposure { get; init; }
    public required List<StatusCount> ByStatus { get; init; }
}

public class CurrencyExposure
{
    public required string Currency { get; init; }
    public decimal Amount { get; init; }
    public int Claims { get; init; }
}

public class StatusCount
{
    public ClaimStatus Status { get; init; }
    public int Count { get; init; }
}
