using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Data;

namespace VeterinaryClinic.Infrastructure;

public sealed class WorkingHoursExceptionService
    : IWorkingHoursExceptionService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IDoctorWorkingHoursService _doctorWorkingHoursService;

    public WorkingHoursExceptionService(
        ApplicationDbContext dbContext,
        IDoctorWorkingHoursService doctorWorkingHoursService)
    {
        _dbContext = dbContext;
        _doctorWorkingHoursService = doctorWorkingHoursService;
    }

    public Task<IReadOnlyList<DoctorScheduleUserDto>> GetDoctorsAsync(
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return _doctorWorkingHoursService.GetDoctorsAsync(
            actingUserId,
            cancellationToken);
    }

    public async Task<IReadOnlyList<WorkingHoursExceptionDto>> GetAllAsync(
        string? doctorId,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        var normalizedDoctorId = NormalizeDoctorId(doctorId);

        if (!await CanManageScopeAsync(
            normalizedDoctorId,
            actingUserId,
            requireActiveDoctor: false,
            cancellationToken))
        {
            return Array.Empty<WorkingHoursExceptionDto>();
        }

        return await _dbContext.WorkingHoursExceptions
            .AsNoTracking()
            .Where(exception => exception.DoctorId == normalizedDoctorId)
            .OrderByDescending(exception => exception.Date)
            .ThenBy(exception => exception.IsClosed ? 0 : 1)
            .ThenBy(exception => exception.StartTime)
            .ThenBy(exception => exception.Id)
            .Select(exception => new WorkingHoursExceptionDto
            {
                Id = exception.Id,
                DoctorId = exception.DoctorId,
                Date = exception.Date,
                IsClosed = exception.IsClosed,
                StartTime = exception.StartTime,
                EndTime = exception.EndTime,
                Reason = exception.Reason,
                IsActive = exception.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<WorkingHoursExceptionDto?> GetByIdAsync(
        Guid exceptionId,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        var exception = await _dbContext.WorkingHoursExceptions
            .AsNoTracking()
            .Where(item => item.Id == exceptionId)
            .Select(item => new WorkingHoursExceptionDto
            {
                Id = item.Id,
                DoctorId = item.DoctorId,
                Date = item.Date,
                IsClosed = item.IsClosed,
                StartTime = item.StartTime,
                EndTime = item.EndTime,
                Reason = item.Reason,
                IsActive = item.IsActive
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (exception is null)
        {
            return null;
        }

        var canManage = await CanManageScopeAsync(
            exception.DoctorId,
            actingUserId,
            requireActiveDoctor: false,
            cancellationToken);

        return canManage ? exception : null;
    }

    public Task<WorkingHoursExceptionOperationResult> CreateAsync(
        string? doctorId,
        SaveWorkingHoursExceptionDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        var normalizedDoctorId = NormalizeDoctorId(doctorId);

        return ExecuteWriteAsync(
            actingUserId,
            async () =>
            {
                if (!await CanManageScopeAsync(
                    normalizedDoctorId,
                    actingUserId,
                    requireActiveDoctor: true,
                    cancellationToken))
                {
                    return Failure(
                        "Нямаш право да добавяш изключение за този обхват или лекарят е неактивен.");
                }

                var error = ValidateDto(dto);

                if (error is not null)
                {
                    return Failure(error);
                }

                var date = dto.Date!.Value;
                TimeOnly? startTime = dto.IsClosed ? null : dto.StartTime;
                TimeOnly? endTime = dto.IsClosed ? null : dto.EndTime;

                error = await ValidateActiveConflictAsync(
                    date,
                    normalizedDoctorId,
                    dto.IsClosed,
                    startTime,
                    endTime,
                    excludedId: null,
                    cancellationToken);

                if (error is not null)
                {
                    return Failure(error);
                }

                var entity = new WorkingHoursException(
                    date: date,
                    isClosed: dto.IsClosed,
                    reason: dto.Reason,
                    startTime: startTime,
                    endTime: endTime,
                    doctorId: normalizedDoctorId);

                _dbContext.WorkingHoursExceptions.Add(entity);

                return Success(entity.Id);
            },
            cancellationToken);
    }

    public Task<WorkingHoursExceptionOperationResult> UpdateAsync(
        Guid exceptionId,
        SaveWorkingHoursExceptionDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteWriteAsync(
            actingUserId,
            async () =>
            {
                var entity = await _dbContext.WorkingHoursExceptions
                    .SingleOrDefaultAsync(
                        item => item.Id == exceptionId,
                        cancellationToken);

                if (entity is null
                    || !await CanManageScopeAsync(
                        entity.DoctorId,
                        actingUserId,
                        requireActiveDoctor: true,
                        cancellationToken))
                {
                    return Failure(
                        "Изключението не е намерено или промяната не е разрешена.");
                }

                var error = ValidateDto(dto);

                if (error is not null)
                {
                    return Failure(error);
                }

                var date = dto.Date!.Value;
                TimeOnly? startTime = dto.IsClosed ? null : dto.StartTime;
                TimeOnly? endTime = dto.IsClosed ? null : dto.EndTime;

                if (entity.IsActive)
                {
                    error = await ValidateActiveConflictAsync(
                        date,
                        entity.DoctorId,
                        dto.IsClosed,
                        startTime,
                        endTime,
                        excludedId: entity.Id,
                        cancellationToken);

                    if (error is not null)
                    {
                        return Failure(error);
                    }
                }

                entity.UpdateDetails(
                    date: date,
                    isClosed: dto.IsClosed,
                    reason: dto.Reason,
                    startTime: startTime,
                    endTime: endTime);

                return Success(entity.Id);
            },
            cancellationToken);
    }

    public Task<WorkingHoursExceptionOperationResult> SetActiveAsync(
        Guid exceptionId,
        bool isActive,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteWriteAsync(
            actingUserId,
            async () =>
            {
                var entity = await _dbContext.WorkingHoursExceptions
                    .SingleOrDefaultAsync(
                        item => item.Id == exceptionId,
                        cancellationToken);

                if (entity is null
                    || !await CanManageScopeAsync(
                        entity.DoctorId,
                        actingUserId,
                        requireActiveDoctor: isActive,
                        cancellationToken))
                {
                    return Failure(
                        "Изключението не е намерено или промяната не е разрешена.");
                }

                if (isActive)
                {
                    var error = await ValidateActiveConflictAsync(
                        entity.Date,
                        entity.DoctorId,
                        entity.IsClosed,
                        entity.StartTime,
                        entity.EndTime,
                        excludedId: entity.Id,
                        cancellationToken);

                    if (error is not null)
                    {
                        return Failure(error);
                    }
                }

                entity.SetActive(isActive);

                return Success(entity.Id);
            },
            cancellationToken);
    }

    private async Task<bool> CanManageScopeAsync(
        string? normalizedDoctorId,
        string actingUserId,
        bool requireActiveDoctor,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(actingUserId))
        {
            return false;
        }

        if (normalizedDoctorId is null)
        {
            return await IsActiveAdminAsync(
                actingUserId,
                cancellationToken);
        }

        var doctors = await GetDoctorsAsync(
            actingUserId,
            cancellationToken);

        return doctors.Any(doctor =>
            doctor.DoctorId == normalizedDoctorId
            && (!requireActiveDoctor || doctor.IsActive));
    }

    private async Task<bool> IsActiveAdminAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        return await (
            from user in _dbContext.Users
            join userRole in _dbContext.UserRoles
                on user.Id equals userRole.UserId
            join role in _dbContext.Roles
                on userRole.RoleId equals role.Id
            where user.Id == userId
                  && user.IsActive
                  && role.NormalizedName == "ADMIN"
            select user.Id)
            .AnyAsync(cancellationToken);
    }

    private async Task<string?> ValidateActiveConflictAsync(
        DateOnly date,
        string? normalizedDoctorId,
        bool isClosed,
        TimeOnly? startTime,
        TimeOnly? endTime,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.WorkingHoursExceptions
            .Where(item =>
                item.IsActive
                && item.Date == date
                && item.DoctorId == normalizedDoctorId);

        if (excludedId.HasValue)
        {
            var id = excludedId.Value;
            query = query.Where(item => item.Id != id);
        }

        if (isClosed)
        {
            if (await query.AnyAsync(cancellationToken))
            {
                return "За тази дата вече има друго активно изключение. Първо го деактивирай.";
            }

            return null;
        }

        if (await query.AnyAsync(
            item => item.IsClosed,
            cancellationToken))
        {
            return "За тази дата вече е отбелязано, че е затворено. Първо деактивирай това изключение.";
        }

        var start = startTime!.Value;
        var end = endTime!.Value;

        var hasOverlap = await query.AnyAsync(
            item =>
                !item.IsClosed
                && item.StartTime < end
                && item.EndTime > start,
            cancellationToken);

        return hasOverlap
            ? "Интервалът се застъпва с друго активно изключение за тази дата."
            : null;
    }

    private async Task<WorkingHoursExceptionOperationResult>
        ExecuteWriteAsync(
            string actingUserId,
            Func<Task<WorkingHoursExceptionOperationResult>> operation,
            CancellationToken cancellationToken)
    {
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            await _dbContext.Database.ExecuteSqlRawAsync(
                """
                DECLARE @lockResult int;

                EXEC @lockResult = sys.sp_getapplock
                    @Resource = N'VeterinaryClinic:ClinicWorkingHours',
                    @LockMode = N'Exclusive',
                    @LockOwner = N'Transaction',
                    @LockTimeout = 10000;

                IF @lockResult < 0
                BEGIN
                    THROW 51001, N'Schedule lock unavailable.', 1;
                END;
                """,
                cancellationToken);

            var result = await operation();

            if (!result.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);

                return result;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return result;
        }
        catch (SqlException exception)
            when (exception.Number == 51001)
        {
            await transaction.RollbackAsync(cancellationToken);

            return Failure(
                "Графикът се променя в момента. Опитай отново.");
        }
    }

    private static string? NormalizeDoctorId(string? doctorId)
    {
        return string.IsNullOrWhiteSpace(doctorId)
            ? null
            : doctorId.Trim();
    }

    private static string? ValidateDto(
        SaveWorkingHoursExceptionDto? dto)
    {
        if (dto is null)
        {
            return "Не са подадени данни за изключението.";
        }

        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            dto,
            new ValidationContext(dto),
            results,
            validateAllProperties: true);

        return isValid
            ? null
            : results.FirstOrDefault()?.ErrorMessage
                ?? "Невалидни данни за изключението.";
    }

    private static WorkingHoursExceptionOperationResult Success(
        Guid exceptionId)
    {
        return new WorkingHoursExceptionOperationResult
        {
            Succeeded = true,
            ExceptionId = exceptionId
        };
    }

    private static WorkingHoursExceptionOperationResult Failure(
        string error)
    {
        return new WorkingHoursExceptionOperationResult
        {
            Succeeded = false,
            Error = error
        };
    }
}