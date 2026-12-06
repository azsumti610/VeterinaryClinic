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
using VeterinaryClinic.Infrastructure.Identity;

namespace VeterinaryClinic.Infrastructure;

public sealed class DoctorWorkingHoursService
    : IDoctorWorkingHoursService
{
    private readonly ApplicationDbContext _dbContext;

    public DoctorWorkingHoursService(
        ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<DoctorScheduleUserDto>>
        GetDoctorsAsync(
            string actingUserId,
            CancellationToken cancellationToken = default)
    {
        var isAdmin = await HasActiveRoleAsync(
            actingUserId,
            "ADMIN",
            cancellationToken);

        if (!isAdmin
            && !await HasActiveRoleAsync(
                actingUserId,
                "DOCTOR",
                cancellationToken))
        {
            return Array.Empty<DoctorScheduleUserDto>();
        }

        var query = GetDoctorUsersQuery();

        if (!isAdmin)
        {
            query = query.Where(user => user.Id == actingUserId);
        }

        return await query
            .OrderByDescending(user => user.IsActive)
            .ThenBy(user => user.UserName)
            .ThenBy(user => user.Id)
            .Select(user => new DoctorScheduleUserDto
            {
                DoctorId = user.Id,
                UserName = user.UserName ?? "(без потребителско име)",
                IsActive = user.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DoctorWorkingHoursDto>>
        GetAllAsync(
            string doctorId,
            string actingUserId,
            CancellationToken cancellationToken = default)
    {
        if (!await CanManageDoctorAsync(
            doctorId,
            actingUserId,
            false,
            cancellationToken))
        {
            return Array.Empty<DoctorWorkingHoursDto>();
        }

        return await _dbContext.DoctorWorkingHours
            .AsNoTracking()
            .Where(hours => hours.DoctorId == doctorId)
            .OrderBy(hours =>
                hours.Day == DayOfWeek.Sunday
                    ? 7
                    : (int)hours.Day)
            .ThenBy(hours => hours.StartTime)
            .ThenBy(hours => hours.Id)
            .Select(hours => new DoctorWorkingHoursDto
            {
                Id = hours.Id,
                DoctorId = hours.DoctorId,
                Day = hours.Day,
                StartTime = hours.StartTime,
                EndTime = hours.EndTime,
                IsActive = hours.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<DoctorWorkingHoursDto?> GetByIdAsync(
        Guid workingHoursId,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        var hours = await _dbContext.DoctorWorkingHours
            .AsNoTracking()
            .Where(hours => hours.Id == workingHoursId)
            .Select(hours => new DoctorWorkingHoursDto
            {
                Id = hours.Id,
                DoctorId = hours.DoctorId,
                Day = hours.Day,
                StartTime = hours.StartTime,
                EndTime = hours.EndTime,
                IsActive = hours.IsActive
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (hours is null
            || !await CanManageDoctorAsync(
                hours.DoctorId,
                actingUserId,
                false,
                cancellationToken))
        {
            return null;
        }

        return hours;
    }

    public Task<DoctorWorkingHoursOperationResult> CreateAsync(
        string doctorId,
        SaveDoctorWorkingHoursDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteWriteAsync(
            actingUserId,
            async () =>
            {
                if (!await CanManageDoctorAsync(
                    doctorId,
                    actingUserId,
                    true,
                    cancellationToken))
                {
                    return Failure(
                        "Невалиден или неактивен лекар, или нямаш право да управляваш графика му.");
                }

                var error = ValidateDto(dto);

                if (error is not null)
                {
                    return Failure(error);
                }

                var startTime = dto.StartTime!.Value;
                var endTime = dto.EndTime!.Value;

                error = await ValidateActiveIntervalAsync(
                    doctorId,
                    dto.Day,
                    startTime,
                    endTime,
                    null,
                    cancellationToken);

                if (error is not null)
                {
                    return Failure(error);
                }

                var hours = new DoctorWorkingHours(
                    doctorId,
                    dto.Day,
                    startTime,
                    endTime);

                _dbContext.DoctorWorkingHours.Add(hours);

                return Success(hours.Id);
            },
            cancellationToken);
    }

    public Task<DoctorWorkingHoursOperationResult> UpdateAsync(
        Guid workingHoursId,
        SaveDoctorWorkingHoursDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteWriteAsync(
            actingUserId,
            async () =>
            {
                var hours = await _dbContext.DoctorWorkingHours
                    .SingleOrDefaultAsync(
                        hours => hours.Id == workingHoursId,
                        cancellationToken);

                if (hours is null
                    || !await CanManageDoctorAsync(
                        hours.DoctorId,
                        actingUserId,
                        true,
                        cancellationToken))
                {
                    return Failure(
                        "Графикът не е намерен или промяната не е разрешена.");
                }

                var error = ValidateDto(dto);

                if (error is not null)
                {
                    return Failure(error);
                }

                var startTime = dto.StartTime!.Value;
                var endTime = dto.EndTime!.Value;

                if (hours.IsActive)
                {
                    error = await ValidateActiveIntervalAsync(
                        hours.DoctorId,
                        dto.Day,
                        startTime,
                        endTime,
                        hours.Id,
                        cancellationToken);

                    if (error is not null)
                    {
                        return Failure(error);
                    }
                }

                hours.UpdateDetails(
                    dto.Day,
                    startTime,
                    endTime);

                return Success(hours.Id);
            },
            cancellationToken);
    }

    public Task<DoctorWorkingHoursOperationResult> SetActiveAsync(
        Guid workingHoursId,
        bool isActive,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteWriteAsync(
            actingUserId,
            async () =>
            {
                var hours = await _dbContext.DoctorWorkingHours
                    .SingleOrDefaultAsync(
                        hours => hours.Id == workingHoursId,
                        cancellationToken);

                if (hours is null
                    || !await CanManageDoctorAsync(
                        hours.DoctorId,
                        actingUserId,
                        isActive,
                        cancellationToken))
                {
                    return Failure(
                        "Графикът не е намерен или промяната не е разрешена.");
                }

                if (isActive)
                {
                    var error = await ValidateActiveIntervalAsync(
                        hours.DoctorId,
                        hours.Day,
                        hours.StartTime,
                        hours.EndTime,
                        hours.Id,
                        cancellationToken);

                    if (error is not null)
                    {
                        return Failure(error);
                    }
                }

                hours.SetActive(isActive);

                return Success(hours.Id);
            },
            cancellationToken);
    }

    private IQueryable<ApplicationUser> GetDoctorUsersQuery()
    {
        return
            from user in _dbContext.Users.AsNoTracking()
            join userRole in _dbContext.UserRoles
                on user.Id equals userRole.UserId
            join role in _dbContext.Roles
                on userRole.RoleId equals role.Id
            where role.NormalizedName == "DOCTOR"
            select user;
    }

    private async Task<bool> HasActiveRoleAsync(
        string userId,
        string normalizedRoleName,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        return await (
            from user in _dbContext.Users
            join userRole in _dbContext.UserRoles
                on user.Id equals userRole.UserId
            join role in _dbContext.Roles
                on userRole.RoleId equals role.Id
            where user.Id == userId
                  && user.IsActive
                  && role.NormalizedName == normalizedRoleName
            select user.Id)
            .AnyAsync(cancellationToken);
    }

    private async Task<bool> CanManageDoctorAsync(
        string doctorId,
        string actingUserId,
        bool requireActiveDoctor,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(doctorId)
            || string.IsNullOrWhiteSpace(actingUserId))
        {
            return false;
        }

        var query = GetDoctorUsersQuery()
            .Where(user => user.Id == doctorId);

        if (requireActiveDoctor)
        {
            query = query.Where(user => user.IsActive);
        }

        if (!await query.AnyAsync(cancellationToken))
        {
            return false;
        }

        if (await HasActiveRoleAsync(
            actingUserId,
            "ADMIN",
            cancellationToken))
        {
            return true;
        }

        return doctorId == actingUserId
            && await HasActiveRoleAsync(
                actingUserId,
                "DOCTOR",
                cancellationToken);
    }

    private async Task<string?> ValidateActiveIntervalAsync(
        string doctorId,
        DayOfWeek day,
        TimeOnly startTime,
        TimeOnly endTime,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var clinicHours = await _dbContext.ClinicWorkingHours
            .AsNoTracking()
            .Where(hours => hours.IsActive && hours.Day == day)
            .ToListAsync(cancellationToken);

        if (!WorkingHoursCoverage.Covers(
            clinicHours,
            day,
            startTime,
            endTime))
        {
            return "Интервалът трябва да бъде изцяло в активното работно време на клиниката, без да преминава през почивка.";
        }

        var query = _dbContext.DoctorWorkingHours
            .Where(hours =>
                hours.IsActive
                && hours.DoctorId == doctorId
                && hours.Day == day);

        if (excludedId.HasValue)
        {
            var id = excludedId.Value;

            query = query.Where(hours => hours.Id != id);
        }

        var hasOverlap = await query.AnyAsync(
            hours =>
                hours.StartTime < endTime
                && hours.EndTime > startTime,
            cancellationToken);

        return hasOverlap
            ? "Интервалът се застъпва с друг активен интервал на този лекар."
            : null;
    }

    private async Task<DoctorWorkingHoursOperationResult>
        ExecuteWriteAsync(
            string actingUserId,
            Func<Task<DoctorWorkingHoursOperationResult>> operation,
            CancellationToken cancellationToken)
    {
        if (!await HasActiveRoleAsync(
                actingUserId,
                "ADMIN",
                cancellationToken)
            && !await HasActiveRoleAsync(
                actingUserId,
                "DOCTOR",
                cancellationToken))
        {
            return Failure(
                "Само активен лекар или администратор може да променя графици.");
        }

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

    private static string? ValidateDto(
        SaveDoctorWorkingHoursDto? dto)
    {
        if (dto is null)
        {
            return "Не са подадени данни за графика.";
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
                ?? "Невалидни данни за графика.";
    }

    private static DoctorWorkingHoursOperationResult Success(
        Guid workingHoursId)
    {
        return new DoctorWorkingHoursOperationResult
        {
            Succeeded = true,
            WorkingHoursId = workingHoursId
        };
    }

    private static DoctorWorkingHoursOperationResult Failure(
        string error)
    {
        return new DoctorWorkingHoursOperationResult
        {
            Succeeded = false,
            Error = error
        };
    }
}