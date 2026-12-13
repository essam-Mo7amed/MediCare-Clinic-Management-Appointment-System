using System.Security.Claims;
using MediCare.Services.Booking;
using MediCare.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DepiProject.Controllers;

[ApiController, Authorize, Route("api/notifications")]
public sealed class NotificationsController(NotificationService notifications) : ControllerBase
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

    [HttpGet]
    public Task<IActionResult> Inbox(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int page = 1,
        CancellationToken ct = default
    ) => Run(() => notifications.GetInbox(Actor, unreadOnly, page, ct));

    [HttpPost("{id:guid}/read")]
    public Task<IActionResult> MarkRead(Guid id, CancellationToken ct) =>
        Run(async () =>
        {
            var (item, unreadCount) = await notifications.MarkRead(Actor, id, ct);
            return new { item, unreadCount };
        });

    [HttpPost("read-all")]
    public Task<IActionResult> MarkAllRead(CancellationToken ct) =>
        Run(async () =>
        {
            var unreadCount = await notifications.MarkAllRead(Actor, ct);
            return new { unreadCount };
        });
}
