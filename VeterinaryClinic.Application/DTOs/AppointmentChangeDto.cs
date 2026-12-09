using System;
using System.Collections.Generic;
using System.Text;
using VeterinaryClinic.Domain.Entities;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class AppointmentChangeDto
    {
        public Guid Id { get; init; }
        public AppointmentChangeType Type { get; init; }
        public string ChangedByUserName { get; init; } = string.Empty;
        public DateTime ChangedAtLocal { get; init; }
        public string Reason { get; init; } = string.Empty;
        public AppointmentStatus? PreviousStatus { get; init; }
        public AppointmentStatus NewStatus { get; init; }
        public string? PreviousDoctorUserName { get; init; }
        public string NewDoctorUserName { get; init; } = string.Empty;
        public DateTime? PreviousStartsAtLocal { get; init; }
        public DateTime NewStartsAtLocal { get; init; }
    }
}
