namespace ClaimsWorkbench.Api.Data;

public enum ClaimEventType
{
    ClaimCreated,
    StatusChanged,
    PriorityChanged,
    RepairerAssigned,
    EstimateChanged,
    ClaimantUpdated,
    FileUploaded,
    MessageSent,
    MessageReceived,
}
