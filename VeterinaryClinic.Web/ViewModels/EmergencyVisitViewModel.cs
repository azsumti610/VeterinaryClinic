using System;
using System.Collections.Generic;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Web.ViewModels;

public sealed class EmergencyVisitViewModel
{
    public StartEmergencyVisitDto Input { get; set; } = new();

    public IReadOnlyList<BookableAnimalDto> Animals { get; set; }
        = Array.Empty<BookableAnimalDto>();

    public IReadOnlyList<DoctorScheduleUserDto> Doctors { get; set; }
        = Array.Empty<DoctorScheduleUserDto>();

    public bool CanSelectDoctor { get; set; }
}