using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Identity;


namespace VeterinaryClinic.Infrastructure.Data.Configurations
{
    public sealed class CoOwnershipRequestConfiguration
    : IEntityTypeConfiguration<CoOwnershipRequest>
    {
        public void Configure(
            EntityTypeBuilder<CoOwnershipRequest> builder)
        {
            builder.ToTable("CoOwnershipRequests", table =>
            {
                table.HasCheckConstraint(
                    "CK_CoOwnershipRequests_DifferentUsers",
                    "[RequestedByUserId] <> [ProposedOwnerId]");
                table.HasCheckConstraint(
                    "CK_CoOwnershipRequests_ValidStatus",
                    "[Status] IN (0, 1, 2)");
            });
            builder.HasKey(request => request.Id);
            builder.Property(request => request.Id)
                .ValueGeneratedNever();
            builder.Property(request => request.RequestedByUserId)
                .HasMaxLength(450)
                .IsRequired();
            builder.Property(request => request.ProposedOwnerId)
                .HasMaxLength(450)
                .IsRequired();
            builder.Property(request => request.ReviewedByUserId)
                .HasMaxLength(450);
            builder.Property(request => request.ReviewReason)
                .HasMaxLength(1000);
            builder.Property(request => request.Status)
                .HasConversion<int>()
                .IsRequired();
            builder.HasOne<Animal>()
                .WithMany()
                .HasForeignKey(request => request.AnimalId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(request => request.RequestedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(request => request.ProposedOwnerId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(request => request.ReviewedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(request => new
            {
                request.AnimalId,
                request.ProposedOwnerId
            })
            .IsUnique()
            .HasFilter("[Status] = 0")
            .HasDatabaseName(
                "IX_CoOwnershipRequests_PendingAnimalOwner");
        }
    }
}
