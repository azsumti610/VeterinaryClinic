using System;
using System.Collections.Generic;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Web.ViewModels;

public sealed class RescheduleAppointmentViewModel
{
    public Guid AppointmentId { get; set; }

    public AppointmentDto? Appointment { get; set; }

    public RescheduleAppointmentDto Input { get; set; } = new();

    public IReadOnlyList<DoctorScheduleUserDto> Doctors { get; set; }
        = Array.Empty<DoctorScheduleUserDto>();
}