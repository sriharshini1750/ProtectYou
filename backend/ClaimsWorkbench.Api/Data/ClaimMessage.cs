namespace ClaimsWorkbench.Api.Data;

public class ClaimMessage
{
    public required string Id { get; set; }
    public required string ClaimId { get; set; }
    public required string RepairerId { get; set; }
    public MessageDirection Direction { get; set; }
    public required string Body { get; set; }
    // The adjuster id for messages sent, or the repairer's name for replies recorded by the adjuster.
    public required string SentBy { get; set; }
    public DateTime SentAt { get; set; }
}
