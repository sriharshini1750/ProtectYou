using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Exceptions;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

[ApiController]
[Route("api/claims/{claimId}/messages")]
public class ClaimMessagesController(IClaimMessageService messageService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ClaimMessage>>> GetMessages(string claimId, CancellationToken cancellationToken)
    {
        var messages = await messageService.GetMessages(claimId, cancellationToken);
        return messages is null ? NotFound() : Ok(messages);
    }

    [HttpPost]
    public async Task<ActionResult<ClaimMessage>> AddMessage(string claimId, [FromBody] MessageInput input,
        CancellationToken cancellationToken)
    {
        try
        {
            var message = await messageService.AddMessage(claimId, input, cancellationToken);
            return message is null ? NotFound() : Ok(message);
        }
        catch (ClaimValidationException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }
}
