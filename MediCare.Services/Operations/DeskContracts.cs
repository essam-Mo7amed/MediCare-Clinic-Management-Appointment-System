using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MediCare.Services.Operations;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RegisterProfile(
    [Required, StringLength(150)] string Name,
    [Required, RegularExpression(@"^\+?[0-9]{7,15}$")] string Phone,
    [EmailAddress, StringLength(254)] string? Email
);

public sealed record DeskPatient(int Id, string Name, string? Phone, string? Email);

public sealed record DeskVisit(
    Guid Reference,
    int DoctorId,
    string Doctor,
    string Patient,
    DateTimeOffset Scheduled,
    DateTimeOffset End,
    string Status,
    int Version,
    DateTimeOffset? Arrival,
    DateTimeOffset? Started,
    DateTimeOffset? Finished
);

public sealed record AttendanceInput(int ExpectedVersion, string? Reason);

public enum AttendanceAction
{
    CheckIn,
    NoShow,
    ArrivedNotSeen,
    Start,
    Complete,
}

public sealed record ClinicDay(
    DateTimeOffset Now,
    DateOnly Day,
    string TimeZoneId,
    IReadOnlyList<DeskVisit> Items
);
