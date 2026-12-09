using MediCare.Services.Directory;
using Xunit;

namespace MediCare.UnitTests;

public class DirectoryTimeRangeTests
{
    [Theory]
    [InlineData(9, 9, "Please provide a valid date and time range.")]
    [InlineData(10, 9, "Please provide a valid date and time range.")]
    [InlineData(8, 10, "Please provide a future time range.")]
    [InlineData(9, 10, "Please provide a future time range.")]
    [InlineData(10, 11, null)]
    public void ValidatesIntervalAgainstLocalStart(int start, int end, string? expected)
    {
        var now = new DateTime(2026, 1, 10, 9, 0, 0);
        var range = new DirectoryTimeRange(now.Date, TimeSpan.FromHours(start), TimeSpan.FromHours(end));
        Assert.Equal(expected, range.ValidationError(now));
    }
}
