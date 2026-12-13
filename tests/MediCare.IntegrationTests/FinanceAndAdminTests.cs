using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DepiProject.Model.Enums;
using MediCare.Data.Booking;
using MediCare.Data.Finance;
using MediCare.Data.Scheduling;
using MediCare.Services.Administration;
using MediCare.Services.Booking;
using MediCare.Services.Clinical;
using MediCare.Services.Finance;
using MediCare.Services.Operations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MediCare.IntegrationTests;

public sealed class FinanceAndAdminTests(ClinicFixture fixture)
    : BookingTestBase(fixture),
        IClassFixture<ClinicFixture>
{
    [Fact]
    public async Task BillingPaymentsConcurrencyPrivacyAndDashboardReconcileWithSql()
    {
        using var manager = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail);
        using var desk = await Desk();
        using var patient = await Patient();
        using var stranger = await Patient();
        using var doctor = clinic.OpenClient();

        var slot = await Offering(patient);
        await AuthorizeLeaveDoctor(doctor, slot.DoctorId);

        // Book 3 appointments: one Completed (eligible), one Confirmed (ineligible), one Cancelled (ineligible)
        var completedBooking = await Read(await patient.PostAsJsonAsync(Route, slot));
        var confirmedBooking = await Read(
            await patient.PostAsJsonAsync(
                Route,
                slot with
                {
                    StartUtc = slot.StartUtc.AddMinutes(30),
                    IdempotencyKey = Guid.NewGuid(),
                }
            )
        );
        var cancelledBooking = await Read(
            await patient.PostAsJsonAsync(
                Route,
                slot with
                {
                    StartUtc = slot.StartUtc.AddMinutes(60),
                    IdempotencyKey = Guid.NewGuid(),
                }
            )
        );
        var noShowBooking = await Read(
            await patient.PostAsJsonAsync(
                Route,
                slot with
                {
                    StartUtc = slot.StartUtc.AddMinutes(90),
                    IdempotencyKey = Guid.NewGuid(),
                }
            )
        );

        (
            await patient.PostAsJsonAsync(
                Changes(cancelledBooking, "cancel"),
                new ChangeRequest(1, Guid.NewGuid(), "patient cancelled")
            )
        ).EnsureSuccessStatusCode();

        // Complete one consultation and mark one NoShow
        clinic.Clock.FixedUtc = completedBooking.StartUtc;
        try
        {
            await Read(await Act(desk, completedBooking, "check-in", 1));
            await Read(await Act(doctor, completedBooking, "start", 2));
            clinic.Clock.FixedUtc = noShowBooking.EndUtc.AddMinutes(5);
            await Read(await Act(doctor, completedBooking, "complete", 3));
            await Read(await Act(desk, noShowBooking, "no-show", 1));
        }
        finally
        {
            clinic.Clock.FixedUtc = null;
        }

        // Seed a private clinical record on the completed visit to verify financial & report privacy
        await using (var dbSeed = clinic.OpenContext())
        {
            dbSeed.Add(
                new MedicalRecord
                {
                    AppointmentId = (
                        await dbSeed.Set<BookingRecord>()
                            .SingleAsync(b => b.Reference == completedBooking.Reference)
                    ).AppointmentId,
                    DoctorId = slot.DoctorId,
                    PatientId = completedBooking.PatientId,
                    Symptoms = "SecretSymptomsXYZ",
                    Diagnosis = "SecretDiagnosisXYZ",
                    TreatmentNotes = "SecretPlanXYZ",
                    Status = "Finalized",
                    Version = 1,
                    CreatedUtc = DateTimeOffset.UtcNow,
                    UpdatedUtc = DateTimeOffset.UtcNow,
                }
            );
            dbSeed.ChangeTracker.Entries<MedicalRecord>().Single().Property("ClinicalNotes").CurrentValue = "SecretInternalNoteXYZ";
            // Update current offering fee to 500 EGP and verify billed fee remains 123.45 EGP
            await dbSeed
                .Set<DoctorOffering>()
                .Where(o => o.DoctorId == slot.DoctorId && o.TypeId == 1)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Fee, 500.00m));
            await dbSeed.SaveChangesAsync();
        }

        // Only the completed booking appears as an eligible charge, at its saved 123.45 EGP booking fee
        var charges = (
            await desk.GetFromJsonAsync<ChargeSummary[]>("/api/finance/charges")
        )!;
        var charge = Assert.Single(charges);
        Assert.Equal(completedBooking.Reference, charge.Reference);
        Assert.Equal(123.45m, charge.Fee);
        Assert.Equal(0m, charge.TotalPaid);
        Assert.Equal(123.45m, charge.OutstandingBalance);
        Assert.Equal("Unpaid", charge.PaymentStatus);

        // Ineligible appointments cannot be billed
        foreach (var ineligible in new[] { confirmedBooking, cancelledBooking, noShowBooking })
        {
            Assert.Equal(
                HttpStatusCode.NotFound,
                (await desk.GetAsync($"/api/finance/charges/{ineligible.Reference}")).StatusCode
            );
            Assert.Equal(
                HttpStatusCode.Conflict,
                (
                    await desk.PostAsJsonAsync(
                        $"/api/finance/charges/{ineligible.Reference}/payments",
                        new RecordPaymentRequest(10m, "Cash", Guid.NewGuid(), null)
                    )
                ).StatusCode
            );
        }

        // Authorization checks
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await doctor.GetAsync("/api/finance/charges")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await patient.GetAsync("/api/finance/charges")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await patient.PostAsJsonAsync(
                    $"/api/finance/charges/{completedBooking.Reference}/payments",
                    new RecordPaymentRequest(10m, "Cash", Guid.NewGuid(), null)
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await stranger.GetAsync($"/api/finance/charges/{completedBooking.Reference}")).StatusCode
        );

        // Validation checks (zero/negative)
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await desk.PostAsJsonAsync(
                    $"/api/finance/charges/{completedBooking.Reference}/payments",
                    new RecordPaymentRequest(0m, "Cash", Guid.NewGuid(), null)
                )
            ).StatusCode
        );

        // Partial payment with formula-like note to verify spreadsheet injection escaping in XLSX export
        var partialKey = Guid.NewGuid();
        var partialBody = new RecordPaymentRequest(50.00m, "Cash", partialKey, "=SUM(1,2)");
        var payPath = $"/api/finance/charges/{completedBooking.Reference}/payments";
        var partialRes = await desk.PostAsJsonAsync(payPath, partialBody);
        partialRes.EnsureSuccessStatusCode();
        var partial = (await partialRes.Content.ReadFromJsonAsync<RecordPaymentResult>())!;
        Assert.Equal("PartiallyPaid", partial.Charge.PaymentStatus);
        Assert.Equal(50.00m, partial.Charge.TotalPaid);
        Assert.Equal(73.45m, partial.Charge.OutstandingBalance);

        // Replay returns identical payment without double charging; different payload with same key returns 409
        var replay = (
            await (await desk.PostAsJsonAsync(payPath, partialBody))
                .Content.ReadFromJsonAsync<RecordPaymentResult>()
        )!;
        Assert.Equal(partial.Payment.Id, replay.Payment.Id);
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await desk.PostAsJsonAsync(payPath, partialBody with { Amount = 60.00m })
            ).StatusCode
        );

        // Concurrent overpayment test: two competing 60.00 EGP payments against 73.45 EGP remaining
        var race = await Task.WhenAll(
            desk.PostAsJsonAsync(
                payPath,
                new RecordPaymentRequest(60.00m, "Card", Guid.NewGuid(), "desk card")
            ),
            manager.PostAsJsonAsync(
                payPath,
                new RecordPaymentRequest(60.00m, "BankTransfer", Guid.NewGuid(), "manager transfer")
            )
        );
        Assert.Single(race, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(race, r => r.StatusCode == HttpStatusCode.Conflict);

        // Pay final remaining 13.45 EGP
        var finalPay = await desk.PostAsJsonAsync(
            payPath,
            new RecordPaymentRequest(13.45m, "Cash", Guid.NewGuid(), "balance settled")
        );
        finalPay.EnsureSuccessStatusCode();
        var paidResult = (await finalPay.Content.ReadFromJsonAsync<RecordPaymentResult>())!;
        Assert.Equal("Paid", paidResult.Charge.PaymentStatus);
        Assert.Equal(123.45m, paidResult.Charge.TotalPaid);
        Assert.Equal(0m, paidResult.Charge.OutstandingBalance);

        // Patient finance overview & clinical privacy check
        var mineJson = await patient.GetStringAsync("/api/finance/mine");
        Assert.DoesNotContain("SecretDiagnosisXYZ", mineJson);
        Assert.DoesNotContain("SecretInternalNoteXYZ", mineJson);
        var mine = (await patient.GetFromJsonAsync<PatientFinanceOverview>("/api/finance/mine"))!;
        Assert.Equal(123.45m, mine.TotalCharged);
        Assert.Equal(123.45m, mine.TotalPaid);
        Assert.Equal(0m, mine.TotalOutstanding);
        Assert.Equal(3, Assert.Single(mine.Charges).Payments.Count);

        var strangerMine = (
            await stranger.GetFromJsonAsync<PatientFinanceOverview>("/api/finance/mine")
        )!;
        Assert.Empty(strangerMine.Charges);

        // Dashboard reconciliation with SQL (window spans today's payment date through scheduled future visit date)
        var from = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(-1));
        var until = DateOnly.FromDateTime(Date.AddDays(1));
        var dash = (
            await manager.GetFromJsonAsync<DashboardSummary>(
                $"/api/Manager/dashboard?from={from:yyyy-MM-dd}&until={until:yyyy-MM-dd}"
            )
        )!;
        await using var db = clinic.OpenContext();
        Assert.Equal(
            await db.Set<PaymentTransaction>().SumAsync(p => p.Amount),
            dash.TotalRecordedPayments
        );
        Assert.Equal(0m, dash.OutstandingBalances);
        Assert.Equal(1, dash.CompletedConsultations);
        Assert.Equal(1, dash.CancelledAppointments);
        Assert.Equal(1, dash.NoShows);
        Assert.NotEmpty(dash.AppointmentsOverTime);
        Assert.NotEmpty(dash.StatusDistribution);
        Assert.NotEmpty(dash.PaymentsOverTime);

        // Reports & PDF/XLSX exports (auth, format, formula escaping, clinical privacy)
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await desk.GetAsync("/api/Manager/dashboard")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await desk.GetAsync("/api/Manager/reports/payments/export?format=pdf")).StatusCode
        );

        var pdfBytes = await manager.GetByteArrayAsync(
            $"/api/Manager/reports/payments/export?format=pdf&from={from:yyyy-MM-dd}&until={until:yyyy-MM-dd}"
        );
        var pdfText = Encoding.Latin1.GetString(pdfBytes);
        Assert.StartsWith("%PDF-1.4", pdfText);
        Assert.Contains("%%EOF", pdfText);
        Assert.DoesNotContain("SecretDiagnosisXYZ", pdfText);
        Assert.DoesNotContain("SecretInternalNoteXYZ", pdfText);

        var xlsxBytes = await manager.GetByteArrayAsync(
            $"/api/Manager/reports/payments/export?format=xlsx&from={from:yyyy-MM-dd}&until={until:yyyy-MM-dd}"
        );
        using (var ms = new MemoryStream(xlsxBytes))
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
        using (var reader = new StreamReader(zip.GetEntry("xl/worksheets/sheet1.xml")!.Open()))
        {
            var sheetXml = await reader.ReadToEndAsync();
            Assert.Contains("'=SUM(1,2)", sheetXml);
            Assert.DoesNotContain("<t>=SUM(1,2)</t>", sheetXml);
            Assert.DoesNotContain("SecretDiagnosisXYZ", sheetXml);
        }

        var apptPdf = await manager.GetByteArrayAsync(
            $"/api/Manager/reports/appointments/export?format=pdf&from={from:yyyy-MM-dd}&until={until:yyyy-MM-dd}"
        );
        Assert.StartsWith("%PDF-1.4", Encoding.Latin1.GetString(apptPdf));
    }

    [Fact]
    public async Task ManagerUserAdministrationProtectsLastManagerAndRevokesDisabledStaff()
    {
        using var manager = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail);
        using var desk = await Desk();
        using var patient = await Patient();

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await desk.GetAsync("/api/Manager/users")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await patient.GetAsync("/api/Manager/users")).StatusCode
        );

        var users = (
            await manager.GetFromJsonAsync<AdminUserItem[]>("/api/Manager/users?role=Receptionist&active=true")
        )!;
        var staff = users.First(u => u.Email.EndsWith("@desk.invalid"));

        // Self/last-manager deactivation must be rejected
        var mgrUser = Assert.Single(
            (await manager.GetFromJsonAsync<AdminUserItem[]>("/api/Manager/users?role=Manager"))!
        );
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await manager.PutAsJsonAsync(
                    $"/api/Manager/users/{mgrUser.UserId}/status",
                    new UpdateUserStatusRequest(false)
                )
            ).StatusCode
        );

        // Deactivate receptionist -> existing JWT immediately rejected on protected call
        var disableRes = await manager.PutAsJsonAsync(
            $"/api/Manager/users/{staff.UserId}/status",
            new UpdateUserStatusRequest(false)
        );
        disableRes.EnsureSuccessStatusCode();

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await desk.GetAsync("/api/finance/charges")).StatusCode
        );

        // Re-enable -> login succeeds again
        (
            await manager.PutAsJsonAsync(
                $"/api/Manager/users/{staff.UserId}/status",
                new UpdateUserStatusRequest(true)
            )
        ).EnsureSuccessStatusCode();
        await Login(desk, staff.Email);
        (await desk.GetAsync("/api/finance/charges")).EnsureSuccessStatusCode();
    }
}
