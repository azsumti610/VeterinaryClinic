using System;
using System.Collections.Generic;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Web.ViewModels;

public sealed class AvailabilityIndexViewModel
{
    public FindAvailableSlotsDto Query { get; init; } = new();

    public IReadOnlyList<ClinicServiceDto> Services { get; init; }
        = Array.Empty<ClinicServiceDto>();

    public IReadOnlyList<DoctorScheduleUserDto> Doctors { get; init; }
        = Array.Empty<DoctorScheduleUserDto>();

    public bool HasSearched { get; init; }

    public IReadOnlyList<AvailableSlotDto> Slots { get; init; }
        = Array.Empty<AvailableSlotDto>();
}