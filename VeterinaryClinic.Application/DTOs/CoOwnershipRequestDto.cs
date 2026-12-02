using System;
using System.Collections.Generic;
using System.Text;
using VeterinaryClinic.Domain.Entities;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class CoOwnershipRequestDto
    {
        public Guid Id { get; init; }
        public Guid AnimalId { get; init; }
        public string AnimalName { get; init; } = string.Empty;
        public string RequestedByUserName { get; init; }
            = string.Empty;
        public string ProposedOwnerEmail { get; init; }
            = string.Empty;
        public DateTime RequestedAtUtc { get; init; }
        public CoOwnershipRequestStatus Status { get; init; }
        public string? ReviewedByUserName { get; init; }
        public DateTime? ReviewedAtUtc { get; init; }
        public string? ReviewReason { get; init; }
    }
}
