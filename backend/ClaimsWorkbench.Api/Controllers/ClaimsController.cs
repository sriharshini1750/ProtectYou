using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.InputData;
using ClaimsWorkbench.Api.IServices;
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
    public async Task<ActionResult<List<Claim>>> GetClaimsByAdjusterId(string adjusterId, CancellationToken cancellationToken)
        => Ok(await _claimService.GetClaimsByAdjusterId(adjusterId, cancellationToken));

    [HttpGet("{claimId}")]
    public async Task<ActionResult<Claim>> GetClaimById(string claimId, CancellationToken cancellationToken)
    {
        var claim = await _claimService.GetClaimById(claimId, cancellationToken);
        return claim is null ? NotFound() : Ok(claim);
    }

    [HttpPut("{claimId}")]
    public async Task<ActionResult<Claim>> UpdateClaim(string claimId, [FromBody] ClaimsInput input, CancellationToken cancellationToken)
    {
        var claim = await _claimService.UpdateClaimAsync(claimId, input, cancellationToken);
        return claim is null ? NotFound() : Ok(claim);
    }
} 
