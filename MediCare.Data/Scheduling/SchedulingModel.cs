using DepiProject.Model;
using MediCare.Services.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Scheduling;

internal static class SchedulingModel
{
    internal static void Configure(ModelBuilder builder)
    {
        var policy = builder.Entity<ClinicPolicy>();
        policy.Property(x => x.Id).ValueGeneratedNever();
        policy.Property(x => x.TimeZoneId).HasMaxLength(100);
        policy.Property(x => x.Currency).HasMaxLength(3);
        policy.ToTable("ClinicSettings", t => t.HasCheckConstraint("CK_ClinicSettings_Policy",
            "[Id]=1 AND [GridMinutes] BETWEEN 1 AND 60 AND [NoticeHours] BETWEEN 0 AND 720 AND [HorizonDays] BETWEEN 1 AND 365 AND [CancellationHours]>=0 AND LEN([Currency])=3"));
        policy.HasData(new ClinicPolicy(1,"Africa/Cairo","EGP",5,2,30,24));
        var types = builder.Entity<AppointmentType>();
        types.Property(x => x.Id).ValueGeneratedNever();
        types.Property(x => x.Name).HasMaxLength(40);
        types.HasIndex(x => x.Name).IsUnique();
        types.HasData(new AppointmentType { Id=1, Name="Consultation" }, new AppointmentType { Id=2, Name="Follow-up" });
        var offers = builder.Entity<DoctorOffering>();
        offers.HasKey(x => new { x.DoctorId,x.TypeId });
        offers.HasOne(x => x.Doctor).WithMany().HasForeignKey(x => x.DoctorId);
        offers.HasOne(x => x.Type).WithMany().HasForeignKey(x => x.TypeId).OnDelete(DeleteBehavior.Restrict);
        offers.Property(x => x.Fee).HasPrecision(12,2);
        offers.Property(x => x.Currency).HasMaxLength(3);
        offers.ToTable("DoctorOfferings",t => t.HasCheckConstraint("CK_DoctorOfferings_Terms",
            "[DurationMinutes] BETWEEN 5 AND 240 AND [Fee]>=0 AND LEN([Currency])=3"));
        var breaks = builder.Entity<DoctorBreak>();
        breaks.HasOne<Doctor>().WithMany().HasForeignKey(x => x.DoctorId);
        breaks.HasIndex(x => new { x.DoctorId,x.DayOfWeek,x.StartTime }).IsUnique();
        breaks.ToTable("DoctorBreaks",t => t.HasCheckConstraint("CK_DoctorBreaks_Interval","[DayOfWeek] BETWEEN 0 AND 6 AND [StartTime]<[EndTime]"));
        var appointments = builder.Entity<Appointment>();
        appointments.HasIndex(x => x.DoctorId);
        appointments.HasIndex(x => new {x.DoctorId,x.StartUtc,x.EndUtc});
        appointments.ToTable("Appointments", t => t.HasCheckConstraint("CK_Appointments_UtcInterval",
            "([StartUtc] IS NULL AND [EndUtc] IS NULL) OR ([StartUtc] IS NOT NULL AND [EndUtc] IS NOT NULL AND [StartUtc]<[EndUtc] AND DATEPART(TZOFFSET,[StartUtc])=0 AND DATEPART(TZOFFSET,[EndUtc])=0)"));
    }
}
