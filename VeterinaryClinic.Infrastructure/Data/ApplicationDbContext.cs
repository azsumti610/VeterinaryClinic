using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Data.Configurations;
using VeterinaryClinic.Infrastructure.Identity;

namespace VeterinaryClinic.Infrastructure.Data
{
    public class ApplicationDbContext( DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<MedicalExam> MedicalExams => Set<MedicalExam>();
        public DbSet<MedicalRecordRevision> MedicalRecordRevisions => Set<MedicalRecordRevision>();
        public DbSet<Animal> Animals => Set<Animal>();
        public DbSet<AnimalOwnership> AnimalOwnerships
                => Set<AnimalOwnership>();
        public DbSet<CoOwnershipRequest> CoOwnershipRequests
        => Set<CoOwnershipRequest>();
        public DbSet<PrimaryOwnerChange> PrimaryOwnerChanges
        => Set<PrimaryOwnerChange>();
        public DbSet<ClinicService> ClinicServices
        => Set<ClinicService>();
        public DbSet<ClinicWorkingHours> ClinicWorkingHours
            => Set<ClinicWorkingHours>();
        public DbSet<DoctorWorkingHours> DoctorWorkingHours
            => Set<DoctorWorkingHours>();
        public DbSet<DoctorAbsence> DoctorAbsences
            => Set<DoctorAbsence>();
        public DbSet<WorkingHoursException> WorkingHoursExceptions
            => Set<WorkingHoursException>();
        public DbSet<Appointment> Appointments
    => Set<Appointment>();

        public DbSet<AppointmentChange> AppointmentChanges
            => Set<AppointmentChange>();
        public DbSet<Visit> Visits
    => Set<Visit>();

        public DbSet<Notification> Notifications
            => Set<Notification>();
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.ApplyConfigurationsFromAssembly(
                typeof(ApplicationDbContext).Assembly);

            builder.Entity<MedicalExam>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.DoctorId)
                    .IsRequired()
                    .HasMaxLength(450);

                entity.Property(e => e.LastModifiedByUserId)
                    .IsRequired()
                    .HasMaxLength(450);

                entity.Property(e => e.ChiefComplaint)
                    .IsRequired()
                    .HasMaxLength(1000);

                entity.Property(e => e.Anamnesis)
                    .HasMaxLength(4000);

                entity.Property(e => e.ClinicalFindings)
                    .HasMaxLength(4000);

                entity.Property(e => e.TemperatureC)
                    .HasPrecision(4, 1);

                entity.Property(e => e.WeightKg)
                    .HasPrecision(6, 2);

                entity.Property(e => e.Conclusion)
                    .HasMaxLength(4000);

                entity.Property(e => e.Recommendations)
                    .HasMaxLength(4000);

                entity.HasIndex(e => e.VisitId)
                    .IsUnique();

                entity.HasIndex(e => new { e.AnimalId, e.CreatedAtUtc });

                entity.HasOne<Visit>()
                    .WithMany()
                    .HasForeignKey(e => e.VisitId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Animal>()
                    .WithMany()
                    .HasForeignKey(e => e.AnimalId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(e => e.DoctorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<MedicalRecordRevision>(entity =>
            {
                entity.HasKey(r => r.Id);

                entity.Property(r => r.RecordType)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(r => r.Reason)
                    .IsRequired()
                    .HasMaxLength(1000);

                entity.Property(r => r.ModifiedByUserId)
                    .IsRequired()
                    .HasMaxLength(450);

                entity.Property(r => r.PreviousSnapshot)
                    .IsRequired();

                entity.HasIndex(r => new { r.RecordType, r.RecordId, r.RevisionNumber })
                    .IsUnique();
            });
        }
    }

}
