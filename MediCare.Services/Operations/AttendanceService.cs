using MediCare.Services.Booking;
using MediCare.Services.Persistence;
using MediCare.Services.Scheduling;

namespace MediCare.Services.Operations;

public sealed class AttendanceService(
    IDeskVisitStore visits,
    IScheduleRepository schedules,
    IBookingStore bookings,
    IAppointmentStore appointments,
    IUnitOfWork work,
    TimeProvider clock
)
{
    public async Task<Receipt> Transition(
        Guid reference,
        string actor,
        AttendanceAction action,
        AttendanceInput input,
        CancellationToken cancellationToken
    )
    {
        var doctorId =
            await visits.Doctor(reference, cancellationToken)
            ?? throw new BookingError(404, "Appointment not found.");
        Receipt? result = null;

        await work.ExecuteInTransactionAsync(
            async token =>
            {
                await schedules.LockDoctor(doctorId, token);
                if (
                    action is AttendanceAction.Start or AttendanceAction.Complete
                    && !await visits.Assigned(doctorId, actor, token)
                )
                    throw new BookingError(
                        403,
                        "Only the assigned approved doctor can change the consultation."
                    );

                var reservation = await visits.Reservation(reference, token);
                var before = reservation.Receipt;
                var patientKey =
                    await bookings.PatientKey(before.PatientId, token)
                    ?? throw new BookingError(409, "Patient profile requires review.");
                await bookings.LockPatient(patientKey, token);

                if (before.Version != input.ExpectedVersion)
                    throw new BookingError(409, "Appointment changed. Refresh and review.");

                var now = clock.GetUtcNow();
                var zone = TimeZoneInfo.FindSystemTimeZoneById(
                    (await schedules.Policy(token)).TimeZoneId
                );
                var today = TimeZoneInfo.ConvertTime(now, zone).Date;
                var reason = input.Reason?.Trim();
                if (
                    reason?.Length > 500
                    || action == AttendanceAction.ArrivedNotSeen && string.IsNullOrEmpty(reason)
                )
                    throw new BookingError(
                        400,
                        "Supply an attendance reason of up to 500 characters."
                    );

                var status = action switch
                {
                    AttendanceAction.CheckIn
                        when before.Status == "Confirmed"
                            && TimeZoneInfo.ConvertTime(before.StartUtc, zone).Date == today =>
                        "CheckedIn",
                    AttendanceAction.Start
                        when before.Status == "CheckedIn"
                            && !await visits.InConsultation(doctorId, token) => "InProgress",
                    AttendanceAction.Complete when before.Status == "InProgress" => "Completed",
                    AttendanceAction.NoShow
                        when before.Status == "Confirmed" && now >= before.EndUtc =>
                        "NoShow",
                    AttendanceAction.ArrivedNotSeen
                        when before.Status == "CheckedIn" => "ArrivedNotSeen",
                    _ => throw new BookingError(
                        409,
                        "The appointment is ineligible for this action."
                    ),
                };

                result = before with { Status = status, Version = before.Version + 1 };
                await appointments.Apply(
                    reservation,
                    result,
                    null,
                    null,
                    actor,
                    new(before.Version, Guid.NewGuid(), reason),
                    status,
                    reference.ToString("N"),
                    now,
                    token
                );
                await work.SaveChangesAsync(token);
            },
            cancellationToken
        );

        return result!;
    }
}
