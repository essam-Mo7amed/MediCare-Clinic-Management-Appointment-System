using System.Text.Json.Serialization;

namespace DepiProject.DTOs;

public sealed record OfferingRequest(
    [property: JsonRequired] int DurationMinutes,
    [property: JsonRequired] decimal Fee,
    [property: JsonRequired] bool Active);

public sealed record BreakRequest(
    [property: JsonRequired] DayOfWeek DayOfWeek,
    [property: JsonRequired] TimeSpan StartTime,
    [property: JsonRequired] TimeSpan EndTime);
