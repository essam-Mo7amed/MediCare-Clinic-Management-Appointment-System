using DepiProject.DTOs;
using MediCare.Services.Persistence;
using MediCare.Services.Scheduling;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DepiProject.Controllers;

// All schedule writers, including the historical endpoints, share this per-doctor transaction.
public sealed class ScheduleWriteFilter(IUnitOfWork work, IScheduleRepository store, TimeProvider clock) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (HttpMethods.IsGet(context.HttpContext.Request.Method)) { await next(); return; }
        var args = context.ActionArguments.AsReadOnly();
        var ct = context.HttpContext.RequestAborted;
        int? hour = args.GetValueOrDefault("workingHourId") as int?;
        int? doctor = args.GetValueOrDefault("doctorId") as int?;
        if (hour is int h) doctor = await store.HourOwner(h,ct);
        if (args.GetValueOrDefault("vacationId") is int v) doctor = await store.VacationOwner(v,ct);
        if (doctor == null) { context.Result = new NotFoundResult(); return; }

        try
        {
            await work.ExecuteInTransactionAsync(async token =>
            {
                if (!await store.LockDoctor(doctor.Value,token)) { context.Result = new NotFoundResult(); return; }
                if (await store.HasProtectedCapacity(doctor.Value,clock.GetUtcNow(),token))
                {
                    context.Result = new ConflictObjectResult("Review existing reservations before changing this doctor's schedule or terms.");
                    return;
                }
                var interval = args.GetValueOrDefault("request") as CreateWorkingHourRequest;
                if (interval != null && !SlotRules.ValidInterval(interval.DayOfWeek,interval.StartTime,interval.EndTime,(await store.Policy(token)).GridMinutes))
                {
                    context.Result = new BadRequestObjectResult("Choose a valid grid-aligned working interval.");
                    return;
                }
                if (hour is int id && await store.Schedule(doctor.Value,token) is {} schedule)
                {
                    var original = schedule.Hours.SingleOrDefault(x => x.Id == id);
                    if (original != null && schedule.Breaks.Any(b => b.DayOfWeek == original.DayOfWeek &&
                        b.StartTime >= original.StartTime && b.EndTime <= original.EndTime &&
                        (interval == null || interval.DayOfWeek != b.DayOfWeek || interval.StartTime > b.StartTime || interval.EndTime < b.EndTime)))
                    {
                        context.Result = new ConflictObjectResult("Remove the affected breaks before changing these hours.");
                        return;
                    }
                }
                var result = await next();
                if (result.Exception != null && !result.ExceptionHandled) result.ExceptionDispatchInfo!.Throw();
                await work.SaveChangesAsync(token);
            },ct);
        }
        catch (MediCare.Services.Booking.BookingError error)
        {
            context.Result = new ObjectResult(new { message = error.Message }) { StatusCode = error.Status };
        }
    }
}
