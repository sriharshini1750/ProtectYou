namespace ClaimsWorkbench.Api.Data;

public class Repairer
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public ClaimType Type { get; set; }
    public string? Market { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
}
