using System;

namespace VeterinaryClinic.Application.DTOs;

public sealed class WorkingHoursExceptionOperationResult
{
    public bool Succeeded { get; init; }

    public string? Error { get; init; }

    public Guid? ExceptionId { get; init; }
}