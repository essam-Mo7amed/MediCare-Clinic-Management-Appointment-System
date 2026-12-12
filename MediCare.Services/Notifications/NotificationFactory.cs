namespace MediCare.Services.Notifications;

// Explicit Notification Factory constructing safe operational content per event type and recipient.
public static class NotificationFactory
{
    public static NotificationDraft Create(NotificationEventContext ctx)
    {
        var when = ctx.LocalStart is DateTime dt
            ? $"{dt:yyyy-MM-dd HH:mm} ({ctx.TimeZoneId})"
            : "scheduled clinic time";
        var doctor = string.IsNullOrWhiteSpace(ctx.DoctorName) ? "your doctor" : ctx.DoctorName;
        var patient = string.IsNullOrWhiteSpace(ctx.PatientName) ? "a patient" : ctx.PatientName;
        var refText = ctx.AppointmentReference?.ToString() ?? "";
        var isDoctor = string.Equals(ctx.Recipient.Role, "Doctor", StringComparison.OrdinalIgnoreCase);

        var (title, message) = ctx.EventType switch
        {
            "AppointmentBooked" or "ReceptionBooked" => isDoctor
                ? ("New appointment booked", $"Appointment with {patient} scheduled for {when}. Ref: {refText}.")
                : ("Appointment confirmed", $"Your appointment with {doctor} is confirmed for {when}. Ref: {refText}."),
            "ReplacementBooked" => isDoctor
                ? ("Replacement appointment scheduled", $"Replacement appointment with {patient} scheduled for {when}. Ref: {refText}.")
                : ("Replacement appointment confirmed", $"Your replacement appointment with {doctor} is confirmed for {when}. Ref: {refText}."),
            "PatientRescheduled" => isDoctor
                ? ("Appointment rescheduled", $"{patient} rescheduled an appointment to {when}. Ref: {refText}.")
                : ("Appointment rescheduled", $"Your appointment with {doctor} was rescheduled to {when}. Ref: {refText}."),
            "PatientCancelled" => isDoctor
                ? ("Appointment cancelled", $"{patient} cancelled the appointment for {when}. Ref: {refText}.")
                : ("Appointment cancelled", $"Your appointment with {doctor} for {when} has been cancelled. Ref: {refText}."),
            "ClinicCancelled" => isDoctor
                ? ("Clinic cancellation recorded", $"Appointment with {patient} for {when} was cancelled by clinic leave. Ref: {refText}.")
                : ("Appointment cancelled by clinic", $"Your appointment with {doctor} for {when} was cancelled due to schedule changes. Clinic staff will contact you. Ref: {refText}."),
            "AppointmentReminder" => isDoctor
                ? ("Upcoming appointment reminder", $"Reminder: consultation with {patient} at {when}. Ref: {refText}.")
                : ("24-hour appointment reminder", $"Reminder: you have an appointment with {doctor} at {when}. Ref: {refText}."),
            "LeaveApproved" => ("Leave request approved", $"Your leave starting {when} has been approved."),
            "LeaveRejected" => ("Leave request rejected", $"Your leave starting {when} was not approved. Open Schedule & leave for details."),
            "LeaveWithdrawn" => ("Leave request withdrawn", $"Your leave starting {when} is marked Withdrawn."),
            _ => ("Clinic update", $"There is an operational update for {when}."),
        };

        return new NotificationDraft(
            ctx.SourceKey,
            ctx.Recipient.UserId,
            ctx.EventType,
            title,
            message,
            ctx.AppointmentReference,
            $"MediCare: {title}",
            message,
            $"MediCare: {message}"
        );
    }
}
