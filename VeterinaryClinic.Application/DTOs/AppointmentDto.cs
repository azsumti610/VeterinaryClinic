using System;
using System.Collections.Generic;
using System.Text;
using VeterinaryClinic.Domain.Entities;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class AppointmentDto
    {
        public Guid Id { get; init; }
        public Guid AnimalId { get; init; }
        public string AnimalName { get; init; } = string.Empty;
        public string DoctorId { get; init; } = string.Empty;
        public string DoctorUserName { get; init; } = string.Empty;
        public Guid ServiceId { get; init; }
        public string ServiceName { get; init; } = string.Empty;
        public ClinicServiceType ServiceType { get; init; }
        public int DurationMinutes { get; init; }
        public int BufferMinutes { get; init; }
        public bool RequiresApproval
            => ServiceType == ClinicServiceType.Surgery;
        public DateTime StartsAtLocal { get; init; }
        public DateTime EndsAtLocal { get; init; }
        public DateTime OccupiedUntilLocal { get; init; }
        public DateTime CreatedAtLocal { get; init; }
        public AppointmentStatus Status { get; init; }
        public string BookedByUserName { get; init; } = string.Empty;
        public bool CanApproveOrReject { get; init; }
        public bool CanCancelOrReschedule { get; init; }
        public IReadOnlyList<AppointmentChangeDto> History { get; init; }
            = Array.Empty<AppointmentChangeDto>();
    }
}
