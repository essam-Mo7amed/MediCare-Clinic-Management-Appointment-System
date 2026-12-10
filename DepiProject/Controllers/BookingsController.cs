using System.Security.Claims;
using MediCare.Services.Booking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DepiProject.Controllers;

[ApiController, Route("api/bookings"), Authorize(Roles = "Patient")]
public sealed class BookingsController(BookingService service, IBookingStore bookings)
    : ControllerBase
{
    private string Actor => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpPost]
    public async Task<IActionResult> Book(BookingRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await service.Book(Actor, request, ct));
        }
        catch (BookingError e)
        {
            return StatusCode(e.Status, new { message = e.Message });
        }
    }

    [HttpGet("{reference:guid}")]
    public async Task<IActionResult> Detail(Guid reference, CancellationToken ct) =>
        await bookings.ByReference(Actor, reference, ct) is { } receipt ? Ok(receipt) : NotFound();
}
