using System.Security.Claims;
using MediCare.Services.Booking;
using MediCare.Services.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DepiProject.Controllers;

[ApiController, Authorize, Route("api/desk")]
public sealed class DeskController(
    ClinicPatientService patients,
    ClinicDayService clinicDay,
    AttendanceService attendance,
    BookingService booking
) : ControllerBase
{
    private string Actor => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private static AttendanceAction ParseAction(string actionName) =>
        actionName switch
        {
            "check-in" => AttendanceAction.CheckIn,
            "no-show" => AttendanceAction.NoShow,
            "arrived-not-seen" => AttendanceAction.ArrivedNotSeen,
            "start" => AttendanceAction.Start,
            "complete" => AttendanceAction.Complete,
            _ => throw new BookingError(404, "Visit action not found."),
        };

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

    [HttpGet("patients"), Authorize(Roles = "Receptionist")]
    public Task<IActionResult> Search([FromQuery] string q, CancellationToken ct) =>
        Run(() => patients.Search(q, ct));

    [HttpPost("patients"), Authorize(Roles = "Receptionist")]
    public Task<IActionResult> Register(RegisterProfile input, CancellationToken ct) =>
        Run(() => patients.Register(input, ct));

    [HttpPost("patients/{id:int}/bookings"), Authorize(Roles = "Receptionist")]
    public Task<IActionResult> Book(int id, BookingRequest input, CancellationToken ct) =>
        Run(() => booking.Book(Actor, input, ct, id));

    [HttpGet("visits"), Authorize(Roles = "Doctor,Receptionist,Manager")]
    public Task<IActionResult> Visits(DateOnly? date, bool waiting, CancellationToken ct) =>
        Run(() => clinicDay.GetDay(date, User.IsInRole("Doctor") ? Actor : null, waiting, ct));

    [HttpPost(
        "visits/{reference:guid}/attendance/{actionName:regex(^(check-in|no-show|arrived-not-seen)$)}"
    )]
    [Authorize(Roles = "Receptionist")]
    public Task<IActionResult> Attendance(
        Guid reference,
        string actionName,
        AttendanceInput input,
        CancellationToken ct
    ) => Run(() => attendance.Transition(reference, Actor, ParseAction(actionName), input, ct));

    [HttpPost(
        "visits/{reference:guid}/consultation/{actionName:regex(^(start|complete)$)}"
    )]
    [Authorize(Roles = "Doctor")]
    public Task<IActionResult> Consult(
        Guid reference,
        string actionName,
        AttendanceInput input,
        CancellationToken ct
    ) => Run(() => attendance.Transition(reference, Actor, ParseAction(actionName), input, ct));

    [HttpPost("visits/{reference:guid}/check-in"), Authorize(Roles = "Receptionist")]
    public Task<IActionResult> CheckIn(
        Guid reference,
        AttendanceInput input,
        CancellationToken ct
    ) => Attendance(reference, "check-in", input, ct);

    [HttpPost("visits/{reference:guid}/no-show"), Authorize(Roles = "Receptionist")]
    public Task<IActionResult> NoShow(
        Guid reference,
        AttendanceInput input,
        CancellationToken ct
    ) => Attendance(reference, "no-show", input, ct);

    [HttpPost("visits/{reference:guid}/arrived-not-seen"), Authorize(Roles = "Receptionist")]
    public Task<IActionResult> ArrivedNotSeen(
        Guid reference,
        AttendanceInput input,
        CancellationToken ct
    ) => Attendance(reference, "arrived-not-seen", input, ct);

    [HttpPost("visits/{reference:guid}/start"), Authorize(Roles = "Doctor")]
    public Task<IActionResult> Start(Guid reference, AttendanceInput input, CancellationToken ct) =>
        Consult(reference, "start", input, ct);

    [HttpPost("visits/{reference:guid}/complete"), Authorize(Roles = "Doctor")]
    public Task<IActionResult> Complete(
        Guid reference,
        AttendanceInput input,
        CancellationToken ct
    ) => Consult(reference, "complete", input, ct);
}
