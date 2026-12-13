using System;
using System.Collections.Generic;
using VeterinaryClinic.Domain.Entities;


namespace VeterinaryClinic.Application.DTOs;

public sealed class AffectedAppointmentDto
{
    public Guid AppointmentId { get; init; }

    public Guid AnimalId { get; init; }

    public string AnimalName { get; init; } = string.Empty;

    public string ServiceName { get; init; } = string.Empty;

    public AppointmentStatus Status { get; init; }

    public string DoctorId { get; init; } = string.Empty;

    public string DoctorUserName { get; init; } = string.Empty;

    public DateTime StartsAtLocal { get; init; }

    public DateTime EndsAtLocal { get; init; }

    public string AbsenceReason { get; init; } = string.Empty;

    public DateTime AbsenceStartsAtLocal { get; init; }

    public DateTime AbsenceEndsAtLocal { get; init; }

    public IReadOnlyList<AppointmentAlternativeDto> Alternatives { get; init; }
        = Array.Empty<AppointmentAlternativeDto>();
}

public sealed class AppointmentAlternativeDto
{
    public string DoctorId { get; init; } = string.Empty;

    public string DoctorUserName { get; init; } = string.Empty;

    public DateTime StartsAtLocal { get; init; }

    public DateTime EndsAtLocal { get; init; }

    public bool IsSameTimeSlot { get; init; }
}