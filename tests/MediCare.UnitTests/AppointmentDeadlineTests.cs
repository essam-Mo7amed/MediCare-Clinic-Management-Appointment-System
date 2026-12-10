using MediCare.Services.Booking;
using Xunit;

namespace MediCare.UnitTests;

public class AppointmentDeadlineTests
{
    [Theory]
    [InlineData("Confirmed", 0, true)]
    [InlineData("Confirmed", -1, false)]
    [InlineData("Cancelled", 1, false)]
    [InlineData("Pending", 1, false)]
    public void UsesSavedInclusiveDeadline(string status, int ticks, bool allowed)
    {
        var now = DateTimeOffset.UnixEpoch;
        Assert.Equal(
            allowed,
            AppointmentManagement.CanChange(status, now.AddHours(24).AddTicks(ticks), 24, now)
        );
    }
}
