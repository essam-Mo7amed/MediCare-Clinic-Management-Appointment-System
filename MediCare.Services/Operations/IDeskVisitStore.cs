using MediCare.Services.Booking;

namespace MediCare.Services.Operations;

public interface IDeskVisitStore
{
    Task<int?> Doctor(Guid reference, CancellationToken cancellationToken);
    Task<bool> Assigned(int doctorId, string actor, CancellationToken cancellationToken);
    Task<bool> InConsultation(int doctorId, CancellationToken cancellationToken);
    Task<Reservation> Reservation(Guid reference, CancellationToken cancellationToken);
    Task<List<DeskVisit>> Day(
        DateTime localDate,
        string? doctorActor,
        bool waiting,
        CancellationToken cancellationToken
    );
}
