using DepiProject.Data;
using DepiProject.Model;
using MediCare.Data.Booking;
using MediCare.Services.Booking;
using MediCare.Services.Operations;
using MediCare.Services.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Operations;

public sealed class DeskPatientStore(DepiDbContext db, IUnitOfWork work, TimeProvider clock)
    : IDeskPatientStore
{
    public Task<List<DeskPatient>> Search(string query, CancellationToken cancellationToken)
    {
        query = query.Trim();
        if (query.Length is < 1 or > 150)
            throw new BookingError(400, "Enter a name, phone or patient number.");

        int.TryParse(query, out int id);
        return db.Patients
            .Where(patient =>
                patient.IsActive
                && (
                    patient.PatientId == id
                    || patient.FullName.Contains(query)
                    || patient.PhoneNumber != null && patient.PhoneNumber.Contains(query)
                )
            )
            .OrderBy(patient => patient.FullName)
            .ThenBy(patient => patient.PatientId)
            .Take(30)
            .Select(patient =>
                new DeskPatient(
                    patient.PatientId,
                    patient.FullName,
                    patient.PhoneNumber,
                    patient.Email
                )
            )
            .ToListAsync(cancellationToken);
    }

    public async Task<DeskPatient> Register(
        RegisterProfile input,
        CancellationToken cancellationToken
    )
    {
        var name = input.Name.Trim();
        var email = input.Email?.Trim();
        var phone = input.Phone.Trim();
        var patient = new Patient
        {
            FullName = name,
            PhoneNumber = phone,
            Email = email,
            CreatedAt = clock.GetUtcNow().UtcDateTime,
        };

        await work.ExecuteInTransactionAsync(
            async token =>
            {
                await CapacityLock.Acquire(db, "desk/register-profile", token);
                if (
                    await db.Patients.AnyAsync(
                        existing =>
                            existing.FullName == name
                            || existing.PhoneNumber == phone
                            || email != null && existing.Email == email,
                        token
                    )
                )
                    throw new BookingError(
                        409,
                        "Potential duplicate. Search existing profiles and verify identity."
                    );

                db.Patients.Add(patient);
                await work.SaveChangesAsync(token);
            },
            cancellationToken,
            System.Data.IsolationLevel.Serializable
        );

        return new(patient.PatientId, name, phone, email);
    }
}
