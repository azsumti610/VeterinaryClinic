using System;
using System.Collections.Generic;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Web.ViewModels;

public sealed class WorkingHoursExceptionsIndexViewModel
{
    public bool CanManageClinic { get; init; }

    public IReadOnlyList<DoctorScheduleUserDto> Doctors { get; init; }
        = Array.Empty<DoctorScheduleUserDto>();

    public string? SelectedDoctorId { get; init; }

    public string SelectedScopeTitle { get; init; } = string.Empty;

    public bool CanModifySelectedScope { get; init; }

    public IReadOnlyList<WorkingHoursExceptionDto> Exceptions { get; init; }
        = Array.Empty<WorkingHoursExceptionDto>();
}