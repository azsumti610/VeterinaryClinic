using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class DoctorWorkingHoursDto
    {
        public Guid Id { get; init; }
        public string DoctorId { get; init; } = string.Empty;
        public DayOfWeek Day { get; init; }
        public TimeOnly StartTime { get; init; }
        public TimeOnly EndTime { get; init; }
        public bool IsActive { get; init; }
    }
}
