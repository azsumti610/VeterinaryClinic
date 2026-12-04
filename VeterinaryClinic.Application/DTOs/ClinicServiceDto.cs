using System;
using VeterinaryClinic.Domain.Entities;

namespace VeterinaryClinic.Application.DTOs;

public sealed class ClinicServiceDto
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public ClinicServiceType Type { get; init; }

    public int DurationMinutes { get; init; }

    public int BufferMinutes { get; init; }

    public bool IsActive { get; init; }

    public bool RequiresApproval
        => Type == ClinicServiceType.Surgery;

    public int TotalOccupiedMinutes
        => DurationMinutes + BufferMinutes;
}