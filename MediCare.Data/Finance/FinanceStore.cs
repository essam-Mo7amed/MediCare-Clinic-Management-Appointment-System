using DepiProject.Data;
using DepiProject.Model.Enums;
using MediCare.Data.Booking;
using MediCare.Services.Booking;
using MediCare.Services.Finance;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Finance;

public sealed class FinanceStore(DepiDbContext db) : IFinanceStore
{
    public Task<int?> AppointmentIdByReference(Guid reference, CancellationToken ct) =>
        db.Set<BookingRecord>()
            .Where(b => b.Reference == reference)
            .Select(b => (int?)b.AppointmentId)
            .SingleOrDefaultAsync(ct);

    public Task LockCharge(int appointmentId, CancellationToken ct) =>
        CapacityLock.Acquire(db, "finance/appointment/" + appointmentId, ct);

    public Task<ChargeSummary?> Charge(
        Guid reference,
        string? patientUserId,
        CancellationToken ct
    ) =>
        (
            from b in db.Set<BookingRecord>()
            where
                b.Reference == reference
                && b.Appointment.Status == AppointmentStatus.Completed
                && (
                    patientUserId == null
                    || (b.Appointment.Patient.UserId == patientUserId && b.Appointment.Patient.IsActive)
                )
            let paid = db.Set<PaymentTransaction>()
                .Where(p => p.AppointmentId == b.AppointmentId)
                .Sum(p => (decimal?)p.Amount) ?? 0m
            select new ChargeSummary(
                b.AppointmentId,
                b.Reference,
                b.Appointment.PatientId,
                b.Appointment.Patient.FullName,
                b.DoctorId,
                b.Appointment.Doctor.DisplayName,
                b.TypeName,
                b.Appointment.StartDateTime,
                db.Set<BookingEvent>()
                    .Where(e => e.AppointmentId == b.AppointmentId && e.Kind == "Completed")
                    .Select(e => (DateTimeOffset?)e.CreatedUtc)
                    .FirstOrDefault(),
                b.Fee,
                b.Currency,
                paid,
                b.Fee - paid < 0m ? 0m : b.Fee - paid,
                paid >= b.Fee ? "Paid" : paid > 0m ? "PartiallyPaid" : "Unpaid"
            )
        ).SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<ChargeSummary>> Charges(
        string? status,
        string? q,
        DateTime? fromLocal,
        DateTime? untilLocal,
        int page,
        CancellationToken ct
    )
    {
        var payments = db.Set<PaymentTransaction>();
        var events = db.Set<BookingEvent>();
        var query =
            from b in db.Set<BookingRecord>()
            where b.Appointment.Status == AppointmentStatus.Completed
            let paid = payments
                .Where(p => p.AppointmentId == b.AppointmentId)
                .Sum(p => (decimal?)p.Amount) ?? 0m
            let paymentStatus = paid >= b.Fee ? "Paid" : paid > 0m ? "PartiallyPaid" : "Unpaid"
            select new
            {
                b.AppointmentId,
                b.Reference,
                b.Appointment.PatientId,
                PatientName = b.Appointment.Patient.FullName,
                b.DoctorId,
                DoctorName = b.Appointment.Doctor.DisplayName,
                b.TypeName,
                LocalStart = b.Appointment.StartDateTime,
                CompletedUtc = events
                    .Where(e => e.AppointmentId == b.AppointmentId && e.Kind == "Completed")
                    .Select(e => (DateTimeOffset?)e.CreatedUtc)
                    .FirstOrDefault(),
                b.Fee,
                b.Currency,
                TotalPaid = paid,
                OutstandingBalance = b.Fee - paid < 0m ? 0m : b.Fee - paid,
                PaymentStatus = paymentStatus,
            };

        if (status != null)
            query = query.Where(x => x.PaymentStatus == status);
        if (fromLocal != null)
            query = query.Where(x => x.LocalStart >= fromLocal);
        if (untilLocal != null)
            query = query.Where(x => x.LocalStart < untilLocal);
        if (q != null)
        {
            var term = q.ToLower();
            query = query.Where(x =>
                x.PatientName.ToLower().Contains(term)
                || x.DoctorName.ToLower().Contains(term)
                || x.Reference.ToString().Contains(term)
            );
        }

        return await query
            .OrderByDescending(x => x.LocalStart)
            .ThenByDescending(x => x.AppointmentId)
            .Skip((page - 1) * 50)
            .Take(50)
            .Select(x => new ChargeSummary(
                x.AppointmentId,
                x.Reference,
                x.PatientId,
                x.PatientName,
                x.DoctorId,
                x.DoctorName,
                x.TypeName,
                x.LocalStart,
                x.CompletedUtc,
                x.Fee,
                x.Currency,
                x.TotalPaid,
                x.OutstandingBalance,
                x.PaymentStatus
            ))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PaymentEntry>> PaymentsFor(
        int appointmentId,
        CancellationToken ct
    ) =>
        await (
            from p in db.Set<PaymentTransaction>()
            join u in db.Users on p.ActorId equals u.Id into staff
            from actor in staff.DefaultIfEmpty()
            where p.AppointmentId == appointmentId
            orderby p.RecordedUtc, p.Id
            select new PaymentEntry(
                p.Id,
                p.Amount,
                p.Currency,
                p.Method,
                p.RecordedUtc,
                actor != null ? actor.FullName : "Staff",
                p.Note
            )
        ).ToListAsync(ct);

    public async Task<IReadOnlyList<ChargeDetail>> PatientCharges(
        string patientUserId,
        CancellationToken ct
    )
    {
        var charges = await (
            from b in db.Set<BookingRecord>()
            where
                b.Appointment.Status == AppointmentStatus.Completed
                && b.Appointment.Patient.UserId == patientUserId
                && b.Appointment.Patient.IsActive
            let paid = db.Set<PaymentTransaction>()
                .Where(p => p.AppointmentId == b.AppointmentId)
                .Sum(p => (decimal?)p.Amount) ?? 0m
            orderby b.Appointment.StartDateTime descending, b.AppointmentId descending
            select new ChargeSummary(
                b.AppointmentId,
                b.Reference,
                b.Appointment.PatientId,
                b.Appointment.Patient.FullName,
                b.DoctorId,
                b.Appointment.Doctor.DisplayName,
                b.TypeName,
                b.Appointment.StartDateTime,
                db.Set<BookingEvent>()
                    .Where(e => e.AppointmentId == b.AppointmentId && e.Kind == "Completed")
                    .Select(e => (DateTimeOffset?)e.CreatedUtc)
                    .FirstOrDefault(),
                b.Fee,
                b.Currency,
                paid,
                b.Fee - paid < 0m ? 0m : b.Fee - paid,
                paid >= b.Fee ? "Paid" : paid > 0m ? "PartiallyPaid" : "Unpaid"
            )
        ).ToListAsync(ct);

        if (charges.Count == 0)
            return [];

        var ids = charges.Select(c => c.AppointmentId).ToArray();
        var payments = await (
            from p in db.Set<PaymentTransaction>()
            join u in db.Users on p.ActorId equals u.Id into staff
            from actor in staff.DefaultIfEmpty()
            where ids.Contains(p.AppointmentId)
            orderby p.RecordedUtc, p.Id
            select new
            {
                p.AppointmentId,
                Entry = new PaymentEntry(
                    p.Id,
                    p.Amount,
                    p.Currency,
                    p.Method,
                    p.RecordedUtc,
                    actor != null ? actor.FullName : "Staff",
                    p.Note
                ),
            }
        ).ToListAsync(ct);

        var lookup = payments.ToLookup(x => x.AppointmentId, x => x.Entry);
        return charges.Select(c => new ChargeDetail(c, lookup[c.AppointmentId].ToList())).ToList();
    }

    public async Task<IReadOnlyList<PaymentHistoryItem>> PaymentHistory(
        DateTimeOffset? fromUtc,
        DateTimeOffset? untilUtc,
        string? method,
        string? q,
        int page,
        CancellationToken ct
    )
    {
        var query =
            from p in db.Set<PaymentTransaction>()
            join u in db.Users on p.ActorId equals u.Id into staff
            from actor in staff.DefaultIfEmpty()
            select new
            {
                p.Id,
                p.Booking.Reference,
                PatientName = p.Booking.Appointment.Patient.FullName,
                DoctorName = p.Booking.Appointment.Doctor.DisplayName,
                p.Amount,
                p.Currency,
                p.Method,
                p.RecordedUtc,
                RecordedBy = actor != null ? actor.FullName : "Staff",
                p.Note,
            };

        if (fromUtc != null)
            query = query.Where(x => x.RecordedUtc >= fromUtc);
        if (untilUtc != null)
            query = query.Where(x => x.RecordedUtc < untilUtc);
        if (method != null)
            query = query.Where(x => x.Method == method);
        if (q != null)
        {
            var term = q.ToLower();
            query = query.Where(x =>
                x.PatientName.ToLower().Contains(term)
                || x.DoctorName.ToLower().Contains(term)
                || x.Reference.ToString().Contains(term)
            );
        }

        return await query
            .OrderByDescending(x => x.RecordedUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * 50)
            .Take(50)
            .Select(x => new PaymentHistoryItem(
                x.Id,
                x.Reference,
                x.PatientName,
                x.DoctorName,
                x.Amount,
                x.Currency,
                x.Method,
                x.RecordedUtc,
                x.RecordedBy,
                x.Note
            ))
            .ToListAsync(ct);
    }

    public Task<bool> StaffCanRecord(string actorId, CancellationToken ct) =>
        db.Users.AnyAsync(
            u =>
                u.Id == actorId
                && u.IsActive
                && db.UserRoles.Any(r =>
                    r.UserId == actorId
                    && db.Roles.Any(role =>
                        role.Id == r.RoleId
                        && (role.Name == "Receptionist" || role.Name == "Manager")
                    )
                ),
            ct
        );

    public async Task<RecordPaymentResult?> Replay(
        int appointmentId,
        string actorId,
        Guid key,
        string fingerprint,
        CancellationToken ct
    )
    {
        var existing = await db.Set<PaymentTransaction>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.ActorId == actorId && x.IdempotencyKey == key,
                ct
            );
        if (existing == null)
            return null;
        if (existing.AppointmentId != appointmentId || existing.Fingerprint != fingerprint)
            throw new BookingError(409, "This payment idempotency key was already used.");

        var reference = await db.Set<BookingRecord>()
            .Where(b => b.AppointmentId == appointmentId)
            .Select(b => b.Reference)
            .SingleAsync(ct);
        var actorName =
            await db.Users.Where(u => u.Id == actorId).Select(u => u.FullName).SingleAsync(ct);
        var charge = (await Charge(reference, null, ct))!;
        return new(
            new PaymentEntry(
                existing.Id,
                existing.Amount,
                existing.Currency,
                existing.Method,
                existing.RecordedUtc,
                actorName,
                existing.Note
            ),
            charge
        );
    }

    public async Task<PaymentEntry> InsertPayment(
        int appointmentId,
        decimal amount,
        string currency,
        string method,
        string actorId,
        Guid key,
        string fingerprint,
        string? note,
        DateTimeOffset recordedUtc,
        CancellationToken ct
    )
    {
        var entity = new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            AppointmentId = appointmentId,
            Amount = amount,
            Currency = currency,
            Method = method,
            ActorId = actorId,
            IdempotencyKey = key,
            Fingerprint = fingerprint,
            Note = note,
            RecordedUtc = recordedUtc,
        };
        db.Add(entity);
        var actorName =
            await db.Users.Where(u => u.Id == actorId).Select(u => u.FullName).SingleAsync(ct);
        return new(entity.Id, amount, currency, method, recordedUtc, actorName, note);
    }
}
