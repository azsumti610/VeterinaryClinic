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
        }
    }

}
