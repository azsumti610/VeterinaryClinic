using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class WorkingHoursExceptionDto
    {
        public Guid Id { get; init; }
        public string? DoctorId { get; init; }
        public DateOnly Date { get; init; }
        public bool IsClosed { get; init; }
        public TimeOnly? StartTime { get; init; }
        public TimeOnly? EndTime { get; init; }
        public string Reason { get; init; } = string.Empty;
        public bool IsActive { get; init; }
    }
}
