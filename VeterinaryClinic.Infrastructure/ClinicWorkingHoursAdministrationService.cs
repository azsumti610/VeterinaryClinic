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

public sealed class ClinicWorkingHoursAdministrationService
    : IClinicWorkingHoursAdministrationService
{
    private readonly ApplicationDbContext _dbContext;

    public ClinicWorkingHoursAdministrationService(
        ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ClinicWorkingHoursDto>> GetAllAsync(
        string adminUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsActiveAdminAsync(
            adminUserId,
            cancellationToken))
        {
            return Array.Empty<ClinicWorkingHoursDto>();
        }

        return await _dbContext.ClinicWorkingHours
            .AsNoTracking()
            .OrderBy(hours =>
                hours.Day == DayOfWeek.Sunday
                    ? 7
                    : (int)hours.Day)
            .ThenBy(hours => hours.StartTime)
            .ThenBy(hours => hours.Id)
            .Select(hours => new ClinicWorkingHoursDto
            {
                Id = hours.Id,
                Day = hours.Day,
                StartTime = hours.StartTime,
                EndTime = hours.EndTime,
                IsActive = hours.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ClinicWorkingHoursDto?> GetByIdAsync(
        Guid workingHoursId,
        string adminUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsActiveAdminAsync(
            adminUserId,
            cancellationToken))
        {
            return null;
        }

        return await _dbContext.ClinicWorkingHours
            .AsNoTracking()
            .Where(hours => hours.Id == workingHoursId)
            .Select(hours => new ClinicWorkingHoursDto
            {
                Id = hours.Id,
                Day = hours.Day,
                StartTime = hours.StartTime,
                EndTime = hours.EndTime,
                IsActive = hours.IsActive
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<ClinicWorkingHoursOperationResult> CreateAsync(
        SaveClinicWorkingHoursDto dto,
        string adminUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAdminWriteAsync(
            adminUserId,
            async () =>
            {
                var error = ValidateDto(dto);

                if (error is not null)
                {
                    return Failure(error);
                }

                var startTime = dto.StartTime!.Value;
                var endTime = dto.EndTime!.Value;

                if (await HasOverlapAsync(
                    dto.Day,
                    startTime,
                    endTime,
                    null,
                    cancellationToken)) 
                {
                    return Failure(
                        "Интервалът се застъпва с друго активно работно време за този ден.");
                }

                var hours = new ClinicWorkingHours(
                    dto.Day,
                    startTime,
                    endTime);

                _dbContext.ClinicWorkingHours.Add(hours);

                return Success(hours.Id);
            },
            cancellationToken);
    }

    public Task<ClinicWorkingHoursOperationResult> UpdateAsync(
        Guid workingHoursId,
        SaveClinicWorkingHoursDto dto,
        string adminUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAdminWriteAsync(
            adminUserId,
            async () =>
            {
                var error = ValidateDto(dto);

                if (error is not null)
                {
                    return Failure(error);
                }

                var hours = await _dbContext.ClinicWorkingHours
                    .SingleOrDefaultAsync(
                        hours => hours.Id == workingHoursId,
                        cancellationToken);

                if (hours is null)
                {
                    return Failure(
                        "Работното време не е намерено.");
                }

                var startTime = dto.StartTime!.Value;
                var endTime = dto.EndTime!.Value;

                if (hours.IsActive
                    && await HasOverlapAsync(
                        dto.Day,
                        startTime,
                        endTime,
                        hours.Id,
                        cancellationToken))
                {
                    return Failure(
                        "Интервалът се застъпва с друго активно работно време за този ден.");
                }

                hours.UpdateDetails(
                    dto.Day,
                    startTime,
                    endTime);

                return Success(hours.Id);
            },
            cancellationToken);
    }

    public Task<ClinicWorkingHoursOperationResult> SetActiveAsync(
        Guid workingHoursId,
        bool isActive,
        string adminUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAdminWriteAsync(
            adminUserId,
            async () =>
            {
                var hours = await _dbContext.ClinicWorkingHours
                    .SingleOrDefaultAsync(
                        hours => hours.Id == workingHoursId,
                        cancellationToken);

                if (hours is null)
                {
                    return Failure(
                        "Работното време не е намерено.");
                }

                if (isActive
                    && await HasOverlapAsync(
                        hours.Day,
                        hours.StartTime,
                        hours.EndTime,
                        hours.Id,
                        cancellationToken))
                {
                    return Failure(
                        "Не може да активираш този интервал, защото се застъпва с друго активно работно време.");
                }

                hours.SetActive(isActive);

                return Success(hours.Id);
            },
            cancellationToken);
    }

    private async Task<bool> HasOverlapAsync(
        DayOfWeek day,
        TimeOnly startTime,
        TimeOnly endTime,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.ClinicWorkingHours
            .Where(hours =>
                hours.IsActive
                && hours.Day == day);

        if (excludedId.HasValue)
        {
            var id = excludedId.Value;

            query = query.Where(hours => hours.Id != id);
        }

        return await query.AnyAsync(
            hours =>
                hours.StartTime < endTime
                && hours.EndTime > startTime,
            cancellationToken);
    }
    private async Task<bool> AreActiveDoctorHoursCoveredAsync(
    CancellationToken cancellationToken)
    {
        var doctorIntervals = await _dbContext.DoctorWorkingHours
            .AsNoTracking()
            .Where(hours => hours.IsActive)
            .Select(hours => new
            {
                hours.Day,
                hours.StartTime,
                hours.EndTime
            })
            .Distinct()
            .ToListAsync(cancellationToken);

        if (doctorIntervals.Count == 0)
        {
            return true;
        }

        var clinicHours = await _dbContext.ClinicWorkingHours
            .AsNoTracking()
            .Where(hours => hours.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var interval in doctorIntervals)
        {
            if (!WorkingHoursCoverage.Covers(
                clinicHours,
                interval.Day,
                interval.StartTime,
                interval.EndTime))
            {
                return false;
            }
        }

        return true;
    }

    private async Task<ClinicWorkingHoursOperationResult>
        ExecuteAdminWriteAsync(
            string adminUserId,
            Func<Task<ClinicWorkingHoursOperationResult>> operation,
            CancellationToken cancellationToken)
    {
        if (!await IsActiveAdminAsync(
            adminUserId,
            cancellationToken))
        {
            return Failure(
                "Само активен администратор може да управлява работното време.");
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
                    THROW 51001, N'Working hours lock unavailable.', 1;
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

            if (!await AreActiveDoctorHoursCoveredAsync(cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);

                _dbContext.ChangeTracker.Clear();

                return Failure(
                    "Промяната не е разрешена, защото оставя активен лекарски график извън работното време на клиниката. " +
                    "Първо коригирай или деактивирай засегнатите лекарски интервали.");
            }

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

    private async Task<bool> IsActiveAdminAsync(
        string userId,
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
                  && role.NormalizedName == "ADMIN"
            select user.Id)
            .AnyAsync(cancellationToken);
    }

    private static string? ValidateDto(
        SaveClinicWorkingHoursDto? dto)
    {
        if (dto is null)
        {
            return "Не са подадени данни за работното време.";
        }

        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            dto,
            new ValidationContext(dto),
            results,
            validateAllProperties: true);

        if (isValid)
        {
            return null;
        }

        return results.FirstOrDefault()?.ErrorMessage
            ?? "Невалидни данни за работното време.";
    }

    private static ClinicWorkingHoursOperationResult Success(
        Guid workingHoursId)
    {
        return new ClinicWorkingHoursOperationResult
        {
            Succeeded = true,
            WorkingHoursId = workingHoursId
        };
    }

    private static ClinicWorkingHoursOperationResult Failure(
        string error)
    {
        return new ClinicWorkingHoursOperationResult
        {
            Succeeded = false,
            Error = error
        };
    }
}