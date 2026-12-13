using System.Security.Claims;
using MediCare.Services.Assistant;
using MediCare.Services.Booking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DepiProject.Controllers;

[ApiController, Authorize, Route("api/assistant")]
public sealed class AssistantController(AssistantService assistant) : ControllerBase
{
    private string Actor => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpPost("ask"), EnableRateLimiting("assistant")]
    public async Task<IActionResult> Ask(
        AssistantQuestionRequest input,
        CancellationToken ct
    )
    {
        try
        {
            var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
            return Ok(await assistant.AskAsync(Actor, roles, input, ct));
        }
        catch (BookingError e)
        {
            return StatusCode(e.Status, new { message = e.Message });
        }
    }
}
