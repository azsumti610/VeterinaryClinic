using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Application.Interfaces;

public interface IWorkingHoursExceptionService
{
    Task<IReadOnlyList<DoctorScheduleUserDto>> GetDoctorsAsync(
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WorkingHoursExceptionDto>> GetAllAsync(
        string? doctorId,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<WorkingHoursExceptionDto?> GetByIdAsync(
        Guid exceptionId,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<WorkingHoursExceptionOperationResult> CreateAsync(
        string? doctorId,
        SaveWorkingHoursExceptionDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<WorkingHoursExceptionOperationResult> UpdateAsync(
        Guid exceptionId,
        SaveWorkingHoursExceptionDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<WorkingHoursExceptionOperationResult> SetActiveAsync(
        Guid exceptionId,
        bool isActive,
        string actingUserId,
        CancellationToken cancellationToken = default);
}