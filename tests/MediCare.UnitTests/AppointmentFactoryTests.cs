using MediCare.Services.Booking;
using MediCare.Services.Scheduling;
using Xunit;

namespace MediCare.UnitTests;

public class AppointmentFactoryTests
{
    [Theory]
    [InlineData(1, false, true)]
    [InlineData(2, false, false)]
    [InlineData(2, true, true)]
    public void FactoryRequiresAgreedTermsAndFollowUpEvidence(
        int type,
        bool eligible,
        bool accepted
    )
    {
        var policy = new ClinicPolicy(1, "Africa/Cairo", "EGP", 5, 2, 30, 24);
        var term = new Term(type, type == 1 ? "Consultation" : "Follow-up", 30, 150m, "EGP", true);
        var utc = DateTimeOffset.UnixEpoch.AddDays(10);
        var slot = new Slot(utc.DateTime, utc.AddMinutes(30).DateTime, utc, utc.AddMinutes(30));
        var request = new BookingRequest(
            1,
            type,
            utc,
            AppointmentFactory.Version(term, policy),
            Guid.NewGuid(),
            true,
            null
        );
        BookingDraft Create(Term t) =>
            AppointmentFactory.Create(
                2,
                "patient",
                request,
                t,
                policy,
                slot,
                eligible,
                "digest",
                utc.AddDays(-1)
            );
        Assert.Throws<BookingError>(() => Create(term with { Fee = 200m }));
        if (!accepted)
            Assert.Throws<BookingError>(() => Create(term));
        else
        {
            var result = Create(term);
            Assert.Equal("Confirmed", result.Receipt.Status);
            Assert.Equal(term.Fee, result.Receipt.Fee);
            Assert.Equal(policy, result.Receipt.Policy);
        }
    }
}
