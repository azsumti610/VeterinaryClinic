using System;
using System.Collections.Generic;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Web.ViewModels;

public sealed class DoctorWorkingHoursIndexViewModel
{
    public IReadOnlyList<DoctorScheduleUserDto> Doctors { get; init; }
        = Array.Empty<DoctorScheduleUserDto>();

    public DoctorScheduleUserDto? SelectedDoctor { get; init; }

    public IReadOnlyList<DoctorWorkingHoursDto> Hours { get; init; }
        = Array.Empty<DoctorWorkingHoursDto>();
}