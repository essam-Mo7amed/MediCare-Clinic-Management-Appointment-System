using System.Security.Claims;
using MediCare.Services.Booking;
using MediCare.Services.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DepiProject.Controllers;

[ApiController, Authorize, Route("api/contact-tasks")]
public sealed class ContactTasksController(IContactStore store, ContactService service)
    : ControllerBase
{
    private string Actor => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private async Task<IActionResult> Run<T>(Func<Task<T>> action)
    {
        try
        {
            return Ok(await action());
        }
        catch (BookingError e)
        {
            return StatusCode(e.Status, new { message = e.Message });
        }
    }

    [HttpGet, Authorize(Roles = "Manager,Receptionist")]
    public Task<IActionResult> List(CancellationToken ct, bool closed = false, int page = 1) =>
        Run(() => store.List(closed, page, ct));

    [HttpGet("{id:int}/attempts"), Authorize(Roles = "Manager,Receptionist")]
    public Task<IActionResult> Attempts(int id, CancellationToken ct) =>
        Run(() => store.Attempts(id, ct));

    [HttpPost("{id:int}/attempts"), Authorize(Roles = "Receptionist")]
    public Task<IActionResult> Act(int id, ContactRequest input, CancellationToken ct) =>
        Run(() => service.Act(id, Actor, input, ct));

    [HttpGet("related/{reference:guid}"), Authorize(Roles = "Patient")]
    public async Task<IActionResult> Related(Guid reference, CancellationToken ct) =>
        Ok(await store.Related(Actor, reference, ct));
}
