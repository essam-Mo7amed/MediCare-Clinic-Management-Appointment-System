using System.Security.Claims;
using MediCare.Services.Clinical;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DepiProject.Controllers;

[ApiController, Authorize(Roles = "Doctor"), Route("api/clinical/visits")]
public sealed class EncounterController(ClinicalService clinical) : ControllerBase
{
    [HttpGet("{reference:guid}")]
    public async Task<IActionResult> Resolve(Guid reference, CancellationToken ct)
    {
        try { return Ok(await clinical.Encounter(reference, User.FindFirstValue(ClaimTypes.NameIdentifier)!, ct)); }
        catch (ClinicalError e) { return StatusCode(e.Status, new { message = e.Message }); }
    }
}
