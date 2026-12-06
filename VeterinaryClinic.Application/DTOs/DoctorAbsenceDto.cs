using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class DoctorAbsenceDto
    {
        public Guid Id { get; init; }
        public string DoctorId { get; init; } = string.Empty;
        public DateTime StartsAtLocal { get; init; }
        public DateTime EndsAtLocal { get; init; }
        public string Reason { get; init; } = string.Empty;
        public bool IsActive { get; init; }
    }
}
