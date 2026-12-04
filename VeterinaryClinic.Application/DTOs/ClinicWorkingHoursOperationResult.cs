using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class ClinicWorkingHoursOperationResult
    {
        public bool Succeeded { get; init; }
        public string? Error { get; init; }
        public Guid? WorkingHoursId { get; init; }
    }
}
