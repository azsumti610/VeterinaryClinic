using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class DoctorScheduleUserDto
    {
        public string DoctorId { get; init; } = string.Empty;
        public string UserName { get; init; } = string.Empty;
        public bool IsActive { get; init; }
    }
}
