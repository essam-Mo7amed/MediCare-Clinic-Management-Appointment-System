using System.Security.Claims;
using MediCare.Services.Booking;
using MediCare.Services.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DepiProject.Controllers;

[ApiController, Authorize, Route("api/leave")]
public sealed class LeaveController(LeaveService service, ILeaveStore store) : ControllerBase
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

    [HttpGet, Authorize(Roles = "Manager")]
    public Task<IActionResult> All(CancellationToken ct) => Run(() => store.List(null, ct));

    [HttpGet("mine"), Authorize(Roles = "Doctor")]
    public Task<IActionResult> Mine(CancellationToken ct) =>
        Run(async () => await store.List(await service.Doctor(Actor, ct), ct));

    [HttpPost, Authorize(Roles = "Doctor")]
    public Task<IActionResult> Submit(SubmitLeave input, CancellationToken ct) =>
        Run(() => service.Submit(Actor, input, ct));

    [HttpGet("{id:guid}/impact"), Authorize(Roles = "Manager")]
    public Task<IActionResult> Impact(Guid id, CancellationToken ct) =>
        Run(() => service.Preview(id, ct));

    [HttpGet("{id:guid}/history"), Authorize(Roles = "Manager,Doctor")]
    public Task<IActionResult> History(Guid id, CancellationToken ct) =>
        Run(async () =>
        {
            var leave = await store.Find(id, ct);
            if (
                leave == null
                || (!User.IsInRole("Manager") && leave.DoctorId != await service.Doctor(Actor, ct))
            )
                throw new BookingError(404, "Leave request not found.");
            return await store.History(id, ct);
        });

    [HttpPost("{id:guid}/approve"), Authorize(Roles = "Manager")]
    public Task<IActionResult> Approve(Guid id, LeaveDecision decision, CancellationToken ct) =>
        Run(() => service.Decide(id, "Approved", Actor, true, decision, ct));

    [HttpPost("{id:guid}/reject"), Authorize(Roles = "Manager")]
    public Task<IActionResult> Reject(Guid id, LeaveDecision decision, CancellationToken ct) =>
        Run(() => service.Decide(id, "Rejected", Actor, true, decision, ct));

    [HttpPost("{id:guid}/withdraw"), Authorize(Roles = "Doctor,Manager")]
    public Task<IActionResult> Withdraw(Guid id, LeaveDecision decision, CancellationToken ct) =>
        Run(() => service.Decide(id, "Withdrawn", Actor, User.IsInRole("Manager"), decision, ct));
}
