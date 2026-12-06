using System;
using System.Collections.Generic;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Web.ViewModels;

public sealed class DoctorAbsencesIndexViewModel
{
    public IReadOnlyList<DoctorScheduleUserDto> Doctors { get; init; }
        = Array.Empty<DoctorScheduleUserDto>();

    public DoctorScheduleUserDto? SelectedDoctor { get; init; }

    public IReadOnlyList<DoctorAbsenceDto> Absences { get; init; }
        = Array.Empty<DoctorAbsenceDto>();
}