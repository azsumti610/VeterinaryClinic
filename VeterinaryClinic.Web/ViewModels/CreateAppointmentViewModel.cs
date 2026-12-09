using System;
using System.Collections.Generic;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Web.ViewModels
{
    public sealed class CreateAppointmentViewModel
    {
        public CreateAppointmentDto Input { get; set; } = new();
        public IReadOnlyList<BookableAnimalDto> Animals { get; set; }
            = Array.Empty<BookableAnimalDto>();
        public IReadOnlyList<ClinicServiceDto> Services { get; set; }
            = Array.Empty<ClinicServiceDto>();
        public IReadOnlyList<DoctorScheduleUserDto> Doctors { get; set; }
            = Array.Empty<DoctorScheduleUserDto>();
    }
}
