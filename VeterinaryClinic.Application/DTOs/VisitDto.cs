using System;
using System.Collections.Generic;
using System.Text;
using VeterinaryClinic.Domain.Entities;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class VisitDto
    {
        public Guid Id { get; init; }
        public Guid AnimalId { get; init; }
        public string AnimalName { get; init; } = string.Empty;
        public string DoctorId { get; init; } = string.Empty;
        public string DoctorUserName { get; init; } = string.Empty;
        public Guid? AppointmentId { get; init; }
        public VisitType Type { get; init; }
        public VisitStatus Status { get; init; }
        public DateTime StartedAtLocal { get; init; }
        public DateTime? CompletedAtLocal { get; init; }
        public int? ArrivalDelayMinutes { get; init; }
        public string ChiefComplaint { get; init; } = string.Empty;
        public string? SummaryNotes { get; init; }
        public bool CanComplete { get; init; }
    }
}
