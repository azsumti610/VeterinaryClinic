using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;
using VeterinaryClinic.Domain.Entities;

namespace VeterinaryClinic.Infrastructure.Data.Configurations
{
    public sealed class ClinicServiceConfiguration
    : IEntityTypeConfiguration<ClinicService>
    {
        public void Configure(
            EntityTypeBuilder<ClinicService> builder)
        {
            builder.ToTable("ClinicServices", table =>
            {
                table.HasCheckConstraint(
                    "CK_ClinicServices_NameNotEmpty",
                    "LEN(LTRIM(RTRIM([Name]))) > 0");
                table.HasCheckConstraint(
                    "CK_ClinicServices_ValidType",
                    "[Type] IN (0, 1)");
                table.HasCheckConstraint(
                    "CK_ClinicServices_ValidDuration",
                    "[DurationMinutes] BETWEEN 1 AND 1440");
                table.HasCheckConstraint(
                    "CK_ClinicServices_ValidBuffer",
                    "[BufferMinutes] >= 0 AND " +
                    "CAST([DurationMinutes] AS bigint) + " +
                    "CAST([BufferMinutes] AS bigint) <= 1440");
            });
            builder.HasKey(service => service.Id);
            builder.Property(service => service.Id)
                .ValueGeneratedNever();
            builder.Property(service => service.Name)
                .HasMaxLength(100)
                .IsRequired();
            builder.Property(service => service.Type)
                .HasConversion<int>()
                .IsRequired();
            builder.Property(service => service.DurationMinutes)
                .IsRequired();
            builder.Property(service => service.BufferMinutes)
                .IsRequired();
            builder.Ignore(service => service.RequiresApproval);
            builder.HasIndex(service => service.Name);
        }
    }
}
