using MediCare.Services.Scheduling;
using Xunit;

namespace MediCare.UnitTests;

public class SlotRulesTests
{
    private static readonly ClinicPolicy Policy = new(1,"Africa/Cairo","EGP",5,2,30,24);
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById(Policy.TimeZoneId);
    private static readonly DateOnly Date = new(2027,1,10);
    private static readonly TimeSpan Nine = TimeSpan.FromHours(9);
    private static DaySchedule Plan(DateOnly date, int minutes=30) => new(1,minutes,
        [new(1,date.DayOfWeek,Nine,Nine.Add(TimeSpan.FromHours(1)))],[],false,[]);
    private static DateTimeOffset First => TimeZoneInfo.ConvertTimeToUtc(Date.ToDateTime(new TimeOnly(9,0)),Zone);

    [Fact]
    public void NoticeAndRollingHorizonIncludeExactStartBoundaries()
    {
        Assert.Equal(First,SlotRules.Calculate(Plan(Date),Date,Policy,First.AddHours(-2)).First().StartUtc);
        Assert.DoesNotContain(SlotRules.Calculate(Plan(Date),Date,Policy,First.AddHours(-2).AddTicks(1)),s=>s.StartUtc==First);
        Assert.Single(SlotRules.Calculate(Plan(Date),Date,Policy,First.AddDays(-30)));
        Assert.Empty(SlotRules.Calculate(Plan(Date),Date,Policy,First.AddDays(-30).AddTicks(-1)));
        Assert.Empty(SlotRules.Calculate(Plan(Date),Date,Policy,First.AddHours(1)));
    }

    [Fact]
    public void FullDurationFitsAndTouchingBreaksAreAllowed()
    {
        var plan = Plan(Date,15) with { Breaks=[new(2,Date.DayOfWeek,Nine.Add(TimeSpan.FromMinutes(15)),Nine.Add(TimeSpan.FromMinutes(45)))] };
        var slots=SlotRules.Calculate(plan,Date,Policy,First.AddDays(-1));
        Assert.Equal(new[]{First,First.AddMinutes(45)},slots.Select(s=>s.StartUtc));
        Assert.Empty(SlotRules.Calculate(plan with { DurationMinutes=30 },Date,Policy,First.AddDays(-1)));
        Assert.False(SlotRules.ValidInterval(Date.DayOfWeek,Nine.Add(TimeSpan.FromMinutes(1)),Nine.Add(TimeSpan.FromHours(1)),5));
        Assert.Empty(SlotRules.Calculate(plan with { Busy=[new(null,null)] },Date,Policy,First.AddDays(-1)));
    }

    [Theory]
    [InlineData(2026,4,24,0)]
    [InlineData(2026,10,29,23)]
    public void CairoSkippedAndRepeatedWallTimesAreExcluded(int year,int month,int day,int hour)
    {
        var date=new DateOnly(year,month,day);
        var wall=date.ToDateTime(new TimeOnly(hour,0));
        Assert.True(Zone.IsInvalidTime(wall) || Zone.IsAmbiguousTime(wall));
        var plan=Plan(date) with {Hours=[new(1,date.DayOfWeek,TimeSpan.FromHours(hour),TimeSpan.FromHours(hour+1))]};
        Assert.Empty(SlotRules.Calculate(plan,date,Policy,new DateTimeOffset(wall,TimeSpan.Zero).AddDays(-1)));
    }
}
