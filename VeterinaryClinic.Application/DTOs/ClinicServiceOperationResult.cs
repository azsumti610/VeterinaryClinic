using System;

namespace VeterinaryClinic.Application.DTOs;

public sealed class ClinicServiceOperationResult
{
    public bool Succeeded { get; init; }

    public string? Error { get; init; }

    public Guid? ServiceId { get; init; }
}