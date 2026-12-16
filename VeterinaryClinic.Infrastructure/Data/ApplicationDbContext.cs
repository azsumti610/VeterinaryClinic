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
        public DbSet<Prescription> Prescriptions => Set<Prescription>();
        public DbSet<TreatmentAdministration> TreatmentAdministrations => Set<TreatmentAdministration>();
        public DbSet<MedicalCase> MedicalCases => Set<MedicalCase>();
        public DbSet<MedicalCaseVisit> MedicalCaseVisits => Set<MedicalCaseVisit>();
        public DbSet<Diagnosis> Diagnoses => Set<Diagnosis>();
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
            builder.Entity<MedicalCase>(entity =>
            {
                entity.HasKey(c => c.Id);

                entity.Property(c => c.OpenedByDoctorId)
                    .IsRequired()
                    .HasMaxLength(450);

                entity.Property(c => c.ClosedByUserId)
                    .HasMaxLength(450);

                entity.Property(c => c.Title)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(c => c.Summary)
                    .HasMaxLength(2000);

                entity.Property(c => c.CloseNotes)
                    .HasMaxLength(2000);

                entity.Property(c => c.ReopenReason)
                    .HasMaxLength(1000);

                entity.HasIndex(c => new { c.AnimalId, c.Status });

                entity.HasOne<Animal>()
                    .WithMany()
                    .HasForeignKey(c => c.AnimalId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(c => c.OpenedByDoctorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<MedicalCaseVisit>(entity =>
            {
                entity.HasKey(v => v.Id);

                entity.Property(v => v.LinkedByUserId)
                    .IsRequired()
                    .HasMaxLength(450);

                entity.HasIndex(v => new { v.MedicalCaseId, v.VisitId })
                    .IsUnique();

                entity.HasOne<MedicalCase>()
                    .WithMany()
                    .HasForeignKey(v => v.MedicalCaseId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Visit>()
                    .WithMany()
                    .HasForeignKey(v => v.VisitId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Diagnosis>(entity =>
            {
                entity.HasKey(d => d.Id);

                entity.Property(d => d.DoctorId)
                    .IsRequired()
                    .HasMaxLength(450);

                entity.Property(d => d.Name)
                    .IsRequired()
                    .HasMaxLength(300);

                entity.Property(d => d.Notes)
                    .HasMaxLength(2000);

                entity.HasIndex(d => d.VisitId);
                entity.HasIndex(d => new { d.AnimalId, d.CreatedAtUtc });

                entity.HasOne<Visit>()
                    .WithMany()
                    .HasForeignKey(d => d.VisitId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Animal>()
                    .WithMany()
                    .HasForeignKey(d => d.AnimalId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<MedicalCase>()
                    .WithMany()
                    .HasForeignKey(d => d.MedicalCaseId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(d => d.DoctorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            builder.Entity<Prescription>(entity =>
            {
                entity.HasKey(p => p.Id);

                entity.Property(p => p.DoctorId)
                    .IsRequired()
                    .HasMaxLength(450);

                entity.Property(p => p.MedicationName)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(p => p.Dosage)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(p => p.Frequency)
                    .IsRequired()
                    .HasMaxLength(150);

                entity.Property(p => p.Instructions)
                    .HasMaxLength(2000);

                entity.HasIndex(p => p.VisitId);
                entity.HasIndex(p => new { p.AnimalId, p.CreatedAtUtc });

                entity.HasOne<Visit>()
                    .WithMany()
                    .HasForeignKey(p => p.VisitId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Animal>()
                    .WithMany()
                    .HasForeignKey(p => p.AnimalId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(p => p.DoctorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<TreatmentAdministration>(entity =>
            {
                entity.HasKey(t => t.Id);

                entity.Property(t => t.AdministeredByDoctorId)
                    .IsRequired()
                    .HasMaxLength(450);

                entity.Property(t => t.MedicationName)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(t => t.Quantity)
                    .HasPrecision(10, 2);

                entity.Property(t => t.Unit)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(t => t.BatchNumber)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(t => t.Notes)
                    .HasMaxLength(2000);

                entity.HasIndex(t => t.VisitId);
                entity.HasIndex(t => new { t.AnimalId, t.AdministeredAtUtc });

                entity.HasOne<Visit>()
                    .WithMany()
                    .HasForeignKey(t => t.VisitId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Animal>()
                    .WithMany()
                    .HasForeignKey(t => t.AnimalId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Prescription>()
                    .WithMany()
                    .HasForeignKey(t => t.PrescriptionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(t => t.AdministeredByDoctorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }

}
