using ClaimsWorkbench.Api.Data;

namespace ClaimsWorkbench.Api.InputData;

public class MessageInput
{
    public string? Body { get; set; }

    // FromRepairer lets the adjuster log a reply the repairer gave by phone or email.
    public MessageDirection Direction { get; set; } = MessageDirection.ToRepairer;
}
