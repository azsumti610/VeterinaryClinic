using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Identity;

namespace VeterinaryClinic.Infrastructure.Data.Configurations
{
    public sealed class DoctorWorkingHoursConfiguration
     : IEntityTypeConfiguration<DoctorWorkingHours>
    {
        public void Configure(
            EntityTypeBuilder<DoctorWorkingHours> builder)
        {
            builder.ToTable("DoctorWorkingHours", table =>
            {
                table.HasCheckConstraint(
                    "CK_DoctorWorkingHours_ValidDay",
                    "[Day] BETWEEN 0 AND 6");
                table.HasCheckConstraint(
                    "CK_DoctorWorkingHours_ValidInterval",
                    "[StartTime] < [EndTime]");
            });
            builder.HasKey(hours => hours.Id);
            builder.Property(hours => hours.Id)
                .ValueGeneratedNever();
            builder.Property(hours => hours.DoctorId)
                .HasMaxLength(450)
                .IsRequired();
            builder.Property(hours => hours.Day)
                .HasConversion<int>()
                .IsRequired();
            builder.Property(hours => hours.StartTime)
                .HasColumnType("time")
                .IsRequired();
            builder.Property(hours => hours.EndTime)
                .HasColumnType("time")
                .IsRequired();
            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(hours => hours.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(hours => new
            {
                hours.DoctorId,
                hours.Day,
                hours.StartTime
            })
            .IsUnique()
            .HasFilter("[IsActive] = 1")
            .HasDatabaseName(
                "IX_DoctorWorkingHours_ActiveDoctorDayStart");
        }
    }
}
