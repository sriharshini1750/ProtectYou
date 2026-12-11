using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RepairersController(IRepairerService repairerService) : ControllerBase
{
    // Pass ?type=Motor or ?type=Property to get only repairers who handle that kind of claim.
    [HttpGet]
    public async Task<ActionResult<List<Repairer>>> GetRepairers([FromQuery] ClaimType? type,
        CancellationToken cancellationToken)
        => Ok(await repairerService.GetRepairers(type, cancellationToken));
}
