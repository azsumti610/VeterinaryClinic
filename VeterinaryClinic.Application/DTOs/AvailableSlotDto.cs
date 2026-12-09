using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class AvailableSlotDto
    {
        public Guid ServiceId { get; init; }
        public string DoctorId { get; init; } = string.Empty;
        public string DoctorUserName { get; init; } = string.Empty;
        public DateTimeOffset StartsAtUtc { get; init; }
        public DateTimeOffset EndsAtUtc { get; init; }
        public DateTimeOffset OccupiedUntilUtc { get; init; }
        public DateTime StartsAtLocal { get; init; }
        public DateTime EndsAtLocal { get; init; }
        public DateTime OccupiedUntilLocal { get; init; }
        public bool RequiresApproval { get; init; }
    }
}
