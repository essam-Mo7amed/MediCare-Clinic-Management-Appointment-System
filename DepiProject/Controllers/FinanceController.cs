using System.Security.Claims;
using MediCare.Services.Booking;
using MediCare.Services.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DepiProject.Controllers;

[ApiController, Authorize, Route("api/finance")]
public sealed class FinanceController(FinanceService finance) : ControllerBase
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

    [HttpGet("charges"), Authorize(Roles = "Receptionist,Manager")]
    public Task<IActionResult> Charges(
        string? status,
        string? q,
        DateOnly? from,
        DateOnly? until,
        CancellationToken ct,
        int page = 1
    ) => Run(() => finance.GetCharges(status, q, from, until, page, ct));

    [HttpGet("charges/{reference:guid}"), Authorize(Roles = "Receptionist,Manager,Patient")]
    public Task<IActionResult> ChargeDetail(Guid reference, CancellationToken ct) =>
        Run(() => finance.GetChargeDetail(reference, User.IsInRole("Patient") ? Actor : null, ct));

    [HttpPost("charges/{reference:guid}/payments"), Authorize(Roles = "Receptionist,Manager")]
    public Task<IActionResult> RecordPayment(
        Guid reference,
        RecordPaymentRequest input,
        CancellationToken ct
    ) => Run(() => finance.RecordPayment(reference, Actor, input, ct));

    [HttpGet("payments"), Authorize(Roles = "Receptionist,Manager")]
    public Task<IActionResult> Payments(
        DateTimeOffset? from,
        DateTimeOffset? until,
        string? method,
        string? q,
        CancellationToken ct,
        int page = 1
    ) => Run(() => finance.GetPaymentHistory(from, until, method, q, page, ct));

    [HttpGet("mine"), Authorize(Roles = "Patient")]
    public Task<IActionResult> Mine(CancellationToken ct) =>
        Run(() => finance.GetPatientFinance(Actor, ct));
}
