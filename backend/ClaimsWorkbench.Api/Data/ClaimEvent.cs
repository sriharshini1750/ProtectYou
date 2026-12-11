namespace ClaimsWorkbench.Api.Data;

// One entry in a claim's history. Events are only ever added, never edited, so they form an audit trail.
public class ClaimEvent
{
    public required string Id { get; set; }
    public required string ClaimId { get; set; }
    public ClaimEventType Type { get; set; }
    public required string Description { get; set; }
    public string? FromValue { get; set; }
    public string? ToValue { get; set; }
    public required string ActorId { get; set; }
    public DateTime OccurredAt { get; set; }
}
