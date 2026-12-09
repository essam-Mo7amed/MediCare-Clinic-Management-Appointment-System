using MediCare.Services.Scheduling;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DepiProject.Controllers;

[ApiController, Route("api/[controller]")]
public sealed class AvailabilityController(IScheduleRepository schedules, SchedulingService service) : ControllerBase
{
    [HttpGet("doctor/{doctorId}"), AllowAnonymous]
    public async Task<IActionResult> Get(int doctorId, [FromQuery] DateOnly date, CancellationToken ct, int typeId = 1)
    {
        if (date == default || typeId is not (1 or 2)) return BadRequest("Choose a valid date and appointment type.");
        if (await schedules.Schedule(doctorId,ct) == null) return NotFound("Doctor not found.");
        var day = await service.Slots(doctorId,date,typeId,ct);
        var slots = day.GetValueOrDefault(doctorId) ?? [];
        return Ok(new {doctorId,date,typeId,isAvailable=slots.Count>0,availableSlots=slots});
    }
}
