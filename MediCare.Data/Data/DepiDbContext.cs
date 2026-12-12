using DepiProject.Model;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DepiProject.Data
{
    public class DepiDbContext : IdentityDbContext<User>
    {
        public DepiDbContext(DbContextOptions<DepiDbContext> options)
            : base(options)
        {
        }

        public DbSet<Patient> Patients { get; set; }

        public DbSet<Doctor> Doctors { get; set; }

        public DbSet<Specialization> Specializations { get; set; }

        public DbSet<PasswordResetOtp> PasswordResetOtps { get; set; }

        public DbSet<WorkingHour> WorkingHours { get; set; }

        public DbSet<DoctorVacation> DoctorVacations { get; set; }

        public DbSet<Appointment> Appointments { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            MediCare.Data.Scheduling.SchedulingModel.Configure(builder);
            MediCare.Data.Booking.BookingModel.Configure(builder);
            MediCare.Data.Operations.LeaveModel.Configure(builder);
            MediCare.Data.Clinical.ClinicalModel.Configure(builder);
            MediCare.Data.Finance.FinanceModel.Configure(builder);
            MediCare.Data.Notifications.NotificationModel.Configure(builder);

            // Patient - User
            builder.Entity<Patient>()
                .HasOne(p => p.User)
                .WithOne()
                .HasForeignKey<Patient>(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Doctor - User
            builder.Entity<Doctor>()
                .HasOne(d => d.User)
                .WithOne()
                .HasForeignKey<Doctor>(d => d.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Doctor - Specialization
            builder.Entity<Doctor>()
                .HasOne(d => d.Specialization)
                .WithMany(s => s.Doctors)
                .HasForeignKey(d => d.SpecializationId)
                .OnDelete(DeleteBehavior.Restrict);

            // Specialization Name
            builder.Entity<Specialization>()
                .HasIndex(s => s.Name)
                .IsUnique();

            // Doctor UserId
            builder.Entity<Doctor>()
                .HasIndex(d => d.UserId)
                .IsUnique();

            // Doctor - WorkingHours
            builder.Entity<WorkingHour>()
                .HasOne(w => w.Doctor)
                .WithMany()
                .HasForeignKey(w => w.DoctorId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<DoctorVacation>()
                .HasOne(v => v.Doctor)
                .WithMany()
                .HasForeignKey(v => v.DoctorId)
                .OnDelete(DeleteBehavior.Cascade);

            // Patient UserId
            builder.Entity<Patient>()
                .HasIndex(p => p.UserId)
                .IsUnique()
                .HasFilter("[UserId] IS NOT NULL");

            // PasswordResetOtp - User
            builder.Entity<PasswordResetOtp>()
                .HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // RequestId must be unique
            builder.Entity<PasswordResetOtp>()
                .HasIndex(x => x.RequestId)
                .IsUnique();

            builder.Entity<PasswordResetOtp>()
                .HasIndex(x => x.UserId);

            builder.Entity<Doctor>()
                .HasOne(d => d.ReviewedByManager)
                .WithMany()
                .HasForeignKey(d => d.ReviewedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasOne(a => a.Doctor)
                .WithMany()
                .HasForeignKey(a => a.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasOne(a => a.Patient)
                .WithMany()
                .HasForeignKey(a => a.PatientId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}