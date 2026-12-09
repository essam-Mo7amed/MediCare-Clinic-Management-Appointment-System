using System.Security.Claims;
using MediCare.Services.Scheduling;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DepiProject.Controllers;

[ApiController, Route("api/scheduling"), ServiceFilter(typeof(ScheduleWriteFilter))]
public sealed class SchedulingController(IScheduleRepository schedules, SchedulingService service, TimeProvider clock) : ControllerBase
{
    [HttpGet("doctor/{doctorId}/terms"), AllowAnonymous]
    public async Task<IActionResult> Terms(int doctorId, CancellationToken ct)
    {
        var schedule = await schedules.Schedule(doctorId,ct);
        if (schedule == null) return NotFound();
        var policy = await schedules.Policy(ct);
        var today = TimeZoneInfo.ConvertTime(clock.GetUtcNow(),TimeZoneInfo.FindSystemTimeZoneById(policy.TimeZoneId));
        return Ok(new {offerings=schedule.Offerings.Where(t => t.Active), policy.TimeZoneId,
            today=DateOnly.FromDateTime(today.DateTime)});
    }

    [HttpGet("doctor/{doctorId}"), Authorize(Roles="Manager")]
    public async Task<IActionResult> Manage(int doctorId,CancellationToken ct) =>
        await schedules.Schedule(doctorId,ct) is {} schedule ? Ok(schedule) : NotFound();

    [HttpGet("mine"), Authorize(Roles="Doctor")]
    public async Task<IActionResult> Mine(CancellationToken ct) =>
        await schedules.OwnDoctor(User.FindFirstValue(ClaimTypes.NameIdentifier)!,ct) is int id ? await Manage(id,ct) : NotFound();

    [HttpPut("doctor/{doctorId}/offerings/{typeId}"), Authorize(Roles="Manager")]
    public async Task<IActionResult> Offering(int doctorId,int typeId,OfferingInput input,CancellationToken ct) =>
        await service.Configure(doctorId,typeId,input,ct) is string error ? BadRequest(error) : Ok(new {message="Offering saved."});

    [HttpPost("doctor/{doctorId}/breaks"), Authorize(Roles="Manager")]
    public async Task<IActionResult> Break(int doctorId,WeeklyInterval input,CancellationToken ct) =>
        await service.AddBreak(doctorId,input,ct) is string error ? BadRequest(error) : Ok(new {message="Break saved."});

    [HttpDelete("doctor/{doctorId}/breaks/{id}"), Authorize(Roles="Manager")]
    public async Task<IActionResult> DeleteBreak(int doctorId,int id,CancellationToken ct) =>
        await schedules.RemoveBreak(doctorId,id,ct) ? Ok(new {message="Break removed."}) : NotFound();
}
