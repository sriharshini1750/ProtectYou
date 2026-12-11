using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Exceptions;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.IServices;
using ClaimsWorkbench.Api.OutputData;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClaimsController : ControllerBase
{
    private readonly IClaimService _claimService;
    public ClaimsController(IClaimService claimService)
    {
        this._claimService = claimService;
    }
    [HttpGet("adjuster/{adjusterId}")]
    public async Task<ActionResult<PagedResult<Claim>>> GetClaimsByAdjusterId(string adjusterId,
        [FromQuery] ClaimQuery claimQuery, CancellationToken cancellationToken)
        => Ok(await _claimService.GetClaimsByAdjusterId(adjusterId, claimQuery, cancellationToken));

    [HttpGet("adjuster/{adjusterId}/summary")]
    public async Task<ActionResult<CaseloadSummary>> GetCaseloadSummary(string adjusterId, CancellationToken cancellationToken)
        => Ok(await _claimService.GetCaseloadSummary(adjusterId, cancellationToken));

    [HttpGet("{claimId}")]
    public async Task<ActionResult<Claim>> GetClaimById(string claimId, CancellationToken cancellationToken)
    {
        var claim = await _claimService.GetClaimById(claimId, cancellationToken);
        return claim is null ? NotFound() : Ok(claim);
    }

    [HttpGet("{claimId}/events")]
    public async Task<ActionResult<List<ClaimEvent>>> GetClaimEvents(string claimId, CancellationToken cancellationToken)
    {
        var events = await _claimService.GetClaimEvents(claimId, cancellationToken);
        return events is null ? NotFound() : Ok(events);
    }

    [HttpPatch("{claimId}")]
    public async Task<ActionResult<Claim>> UpdateClaim(string claimId, [FromBody] ClaimsInput input, CancellationToken cancellationToken)
    {
        try
        {
            var claim = await _claimService.UpdateClaimAsync(claimId, input, cancellationToken);
            return claim is null ? NotFound() : Ok(claim);
        }
        catch (ClaimValidationException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }
} 
