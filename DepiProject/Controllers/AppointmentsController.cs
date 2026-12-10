using System.Security.Claims;
using MediCare.Services.Booking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DepiProject.Controllers;

[ApiController, Authorize, Route("api/appointments")]
public sealed class AppointmentsController(AppointmentManagement service, IAppointmentStore store)
    : ControllerBase
{
    private string Actor => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private async Task<IActionResult> ResultOf<T>(Task<T> task)
    {
        try
        {
            return Ok(await task);
        }
        catch (BookingError e)
        {
            return StatusCode(e.Status, new { message = e.Message });
        }
    }

    [HttpGet("mine"), Authorize(Roles = "Patient")]
    public Task<IActionResult> Mine([FromQuery] AppointmentFilter filter, CancellationToken ct) =>
        ResultOf(store.List(Actor, AppointmentScope.Patient, filter, ct));

    [HttpGet("assigned"), Authorize(Roles = "Doctor")]
    public Task<IActionResult> Assigned(
        [FromQuery] AppointmentFilter filter,
        CancellationToken ct
    ) => ResultOf(store.List(Actor, AppointmentScope.Assigned, filter, ct));

    [HttpGet("operations"), Authorize(Roles = "Manager,Receptionist")]
    public Task<IActionResult> Operations(
        [FromQuery] AppointmentFilter filter,
        CancellationToken ct
    ) => ResultOf(store.List(Actor, AppointmentScope.Operations, filter, ct));

    [HttpGet("{reference:guid}/history"), Authorize(Roles = "Patient")]
    public Task<IActionResult> History(Guid reference, CancellationToken ct) =>
        ResultOf(store.History(Actor, reference, ct));

    [HttpGet("{reference:guid}/replacement-slots"), Authorize(Roles = "Patient")]
    public Task<IActionResult> Options(
        Guid reference,
        [FromQuery] DateOnly date,
        CancellationToken ct
    ) => ResultOf(service.Options(Actor, reference, date, ct));

    [HttpPost("{reference:guid}/cancel"), Authorize(Roles = "Patient")]
    public Task<IActionResult> Cancel(
        Guid reference,
        ChangeRequest request,
        CancellationToken ct
    ) => ResultOf(service.Change(Actor, reference, false, request, ct));

    [HttpPost("{reference:guid}/reschedule"), Authorize(Roles = "Patient")]
    public Task<IActionResult> Reschedule(
        Guid reference,
        ChangeRequest request,
        CancellationToken ct
    ) => ResultOf(service.Change(Actor, reference, true, request, ct));
}
