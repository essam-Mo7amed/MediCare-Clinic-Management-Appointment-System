using DepiProject.Data;
using DepiProject.Model;
using DepiProject.Model.Enums;
using MediCare.Services.Clinical;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Clinical;

public sealed class ClinicalStore(DepiDbContext db) : IClinicalStore
{
    public Task<int?> Resolve(Guid reference, string actor, CancellationToken ct) =>
        db.Set<MediCare.Data.Booking.BookingRecord>().Where(b => b.Reference == reference &&
            b.Appointment.Doctor.UserId == actor && b.Appointment.Doctor.IsActive &&
            b.Appointment.Doctor.User.IsActive && b.Appointment.Doctor.ApprovalStatus == DoctorApprovalStatus.Approved)
            .Select(b => (int?)b.AppointmentId).SingleOrDefaultAsync(ct);

    public Task<ClinicalVisit?> AssignedAppointment(int appointmentId, string actor, CancellationToken ct) =>
        db.Appointments.Where(a => a.AppointmentId == appointmentId && a.Doctor.UserId == actor &&
                a.Doctor.IsActive && a.Doctor.User.IsActive && a.Doctor.ApprovalStatus == DoctorApprovalStatus.Approved)
            .Select(a => new ClinicalVisit(a.AppointmentId, a.DoctorId, a.PatientId, a.Status.ToString()))
            .SingleOrDefaultAsync(ct);

    public Task<MedicalRecord?> DoctorRecord(int appointmentId, string actor, CancellationToken ct) =>
        ClinicalRecords().SingleOrDefaultAsync(r =>
            r.AppointmentId == appointmentId && db.Doctors.Any(d => d.DoctorId == r.DoctorId && d.UserId == actor &&
                d.IsActive && d.User.IsActive && d.ApprovalStatus == DoctorApprovalStatus.Approved), ct);

    public Task<MedicalRecord?> PatientRecord(int appointmentId, string actor, CancellationToken ct) =>
        ClinicalRecords().SingleOrDefaultAsync(r =>
            r.AppointmentId == appointmentId && r.Status == "Released" && db.Patients.Any(p => p.PatientId == r.PatientId &&
                p.UserId == actor && p.IsActive && p.User != null && p.User.IsActive), ct);

    public async Task<IReadOnlyList<MedicalRecord>> PatientRecords(string actor, CancellationToken ct) =>
        await ClinicalRecords().AsNoTracking()
            .Where(r => r.Status == "Released" && db.Patients.Any(p => p.PatientId == r.PatientId &&
                p.UserId == actor && p.IsActive && p.User != null && p.User.IsActive))
            .OrderByDescending(r => r.CreatedUtc).ToListAsync(ct);

    public async Task<IReadOnlyList<MedicalRecord>> DoctorPatientHistory(
    int patientId,
    string actor,
    CancellationToken ct)
    {
        var assigned = await db.Appointments.AnyAsync(a =>
            a.PatientId == patientId &&
            (a.Status == AppointmentStatus.InProgress ||
             a.Status == AppointmentStatus.Completed) &&
            a.Doctor.UserId == actor &&
            a.Doctor.IsActive &&
            a.Doctor.User.IsActive &&
            a.Doctor.ApprovalStatus == DoctorApprovalStatus.Approved,
            ct);

        if (!assigned)
            return [];

        return await ClinicalRecords()
            .AsNoTracking()
            .Where(r =>
                r.PatientId == patientId &&
                r.Status == "Released" &&
                db.Patients.Any(p =>
                    p.PatientId == patientId &&
                    p.IsActive &&
                    p.User != null &&
                    p.User.IsActive))
            .OrderByDescending(r => r.CreatedUtc)
            .ToListAsync(ct);
    }
    public async Task<IReadOnlyList<MedicalRecord>> PatientPrescriptions(string actor, CancellationToken ct) =>
        await ClinicalRecords().AsNoTracking()
            .Where(r => r.Status == "Released" && r.Prescription != null && db.Patients.Any(p =>
                p.PatientId == r.PatientId && p.UserId == actor && p.IsActive && p.User != null && p.User.IsActive))
            .OrderByDescending(r => r.CreatedUtc).ToListAsync(ct);

    public Task<PrescriptionVersion?> DoctorPrescriptionVersion(int versionId, string actor, CancellationToken ct) =>
        db.Set<PrescriptionVersion>().Include(v => v.Items)
            .Include(v => v.Prescription).ThenInclude(p => p.MedicalRecord)
            .SingleOrDefaultAsync(v => v.Id == versionId && db.Appointments.Any(a => a.AppointmentId == v.Prescription.MedicalRecord.AppointmentId && a.PatientId == v.Prescription.MedicalRecord.PatientId && a.DoctorId == v.Prescription.MedicalRecord.DoctorId) && db.Doctors.Any(d =>
                d.DoctorId == v.Prescription.MedicalRecord.DoctorId && d.UserId == actor && d.IsActive &&
                d.User.IsActive && d.ApprovalStatus == DoctorApprovalStatus.Approved), ct);

    public Task<PrescriptionVersion?> PatientPrescriptionVersion(int versionId, string actor, CancellationToken ct) =>
        db.Set<PrescriptionVersion>().Include(v => v.Items)
            .Include(v => v.Prescription).ThenInclude(p => p.MedicalRecord)
            .SingleOrDefaultAsync(v => v.Id == versionId && db.Appointments.Any(a => a.AppointmentId == v.Prescription.MedicalRecord.AppointmentId && a.PatientId == v.Prescription.MedicalRecord.PatientId && a.DoctorId == v.Prescription.MedicalRecord.DoctorId) && v.ReleasedUtc != null &&
                v.Prescription.MedicalRecord.Status == "Released" && db.Patients.Any(p =>
                    p.PatientId == v.Prescription.MedicalRecord.PatientId && p.UserId == actor && p.IsActive && p.User != null && p.User.IsActive), ct);

    public Task<ClinicalDocument?> DoctorDocument(Guid id, string actor, CancellationToken ct) =>
        db.Set<ClinicalDocument>().Include(d => d.MedicalRecord)
            .SingleOrDefaultAsync(d => d.Id == id && db.Appointments.Any(a => a.AppointmentId == d.MedicalRecord.AppointmentId && a.PatientId == d.MedicalRecord.PatientId && a.DoctorId == d.MedicalRecord.DoctorId) && db.Doctors.Any(doctor =>
                doctor.DoctorId == d.MedicalRecord.DoctorId && doctor.UserId == actor && doctor.IsActive &&
                doctor.User.IsActive && doctor.ApprovalStatus == DoctorApprovalStatus.Approved), ct);

    public Task<ClinicalDocument?> PatientDocument(Guid id, string actor, CancellationToken ct) =>
        db.Set<ClinicalDocument>().Include(d => d.MedicalRecord)
            .SingleOrDefaultAsync(d => d.Id == id && db.Appointments.Any(a => a.AppointmentId == d.MedicalRecord.AppointmentId && a.PatientId == d.MedicalRecord.PatientId && a.DoctorId == d.MedicalRecord.DoctorId) && d.Status == "Released" && d.MedicalRecord.Status == "Released" &&
                db.Patients.Any(p => p.PatientId == d.MedicalRecord.PatientId && p.UserId == actor && p.IsActive && p.User != null && p.User.IsActive), ct);
    public async Task<(string PatientName, string DoctorName)?> PrescriptionParties(
    int versionId,
    CancellationToken ct)
    {
        var parties = await db.Set<PrescriptionVersion>()
            .Where(v => v.Id == versionId)
            .Select(v => new
            {
                PatientName = db.Patients
                    .Where(p => p.PatientId == v.Prescription.MedicalRecord.PatientId)
                    .Select(p => p.FullName)
                    .FirstOrDefault(),

                DoctorName = db.Doctors
                    .Where(d => d.DoctorId == v.Prescription.MedicalRecord.DoctorId)
                    .Select(d => d.DisplayName)
                    .FirstOrDefault()
            })
            .SingleOrDefaultAsync(ct);

        if (parties?.PatientName is null || parties.DoctorName is null)
            return null;

        return (parties.PatientName, parties.DoctorName);
    }
    public void Add(MedicalRecord record) => db.Add(record);
    public void Add(ClinicalDocument document) => db.Add(document);

    private IQueryable<MedicalRecord> ClinicalRecords() => db.Set<MedicalRecord>().AsSplitQuery()
        .Where(r => db.Appointments.Any(a => a.AppointmentId == r.AppointmentId && a.PatientId == r.PatientId && a.DoctorId == r.DoctorId))
        .Include(r => r.Amendments)
        .Include(r => r.Documents)
        .Include(r => r.Prescription).ThenInclude(p => p!.Versions).ThenInclude(v => v.Items);
}
