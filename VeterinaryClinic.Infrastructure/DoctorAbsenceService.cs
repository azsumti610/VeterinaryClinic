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

public sealed class DoctorAbsenceService : IDoctorAbsenceService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IDoctorWorkingHoursService _doctorWorkingHoursService;
    private readonly ClinicTimeZone _clinicTimeZone;

    public DoctorAbsenceService(
        ApplicationDbContext dbContext,
        IDoctorWorkingHoursService doctorWorkingHoursService,
        ClinicTimeZone clinicTimeZone)
    {
        _dbContext = dbContext;
        _doctorWorkingHoursService = doctorWorkingHoursService;
        _clinicTimeZone = clinicTimeZone;
    }

    public Task<IReadOnlyList<DoctorScheduleUserDto>> GetDoctorsAsync(
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return _doctorWorkingHoursService.GetDoctorsAsync(
            actingUserId,
            cancellationToken);
    }

    public async Task<IReadOnlyList<DoctorAbsenceDto>> GetAllAsync(
        string doctorId,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        var doctors = await GetDoctorsAsync(
            actingUserId,
            cancellationToken);

        if (!CanManageDoctor(doctors, doctorId, false))
        {
            return Array.Empty<DoctorAbsenceDto>();
        }

        var absences = await _dbContext.DoctorAbsences
            .AsNoTracking()
            .Where(absence => absence.DoctorId == doctorId)
            .OrderByDescending(absence => absence.StartsAtUtc)
            .ThenBy(absence => absence.Id)
            .ToListAsync(cancellationToken);

        return absences.Select(ToDto).ToList();
    }

    public async Task<DoctorAbsenceDto?> GetByIdAsync(
        Guid absenceId,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        var absence = await _dbContext.DoctorAbsences
            .AsNoTracking()
            .SingleOrDefaultAsync(
                absence => absence.Id == absenceId,
                cancellationToken);

        if (absence is null)
        {
            return null;
        }

        var doctors = await GetDoctorsAsync(
            actingUserId,
            cancellationToken);

        return CanManageDoctor(doctors, absence.DoctorId, false)
            ? ToDto(absence)
            : null;
    }

    public Task<DoctorAbsenceOperationResult> CreateAsync(
        string doctorId,
        SaveDoctorAbsenceDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteWriteAsync(
            actingUserId,
            async doctors =>
            {
                if (!CanManageDoctor(doctors, doctorId, true))
                {
                    return Failure(
                        "Невалиден или неактивен лекар, или нямаш право да управляваш отсъствията му.");
                }

                var error = ValidateAndConvert(
                    dto,
                    out var startsAtUtc,
                    out var endsAtUtc);

                if (error is not null)
                {
                    return Failure(error);
                }

                if (await HasOverlapAsync(
                    doctorId,
                    startsAtUtc,
                    endsAtUtc,
                    null,
                    cancellationToken))
                {
                    return Failure(
                        "Периодът се застъпва с друго активно отсъствие на този лекар.");
                }

                var absence = new DoctorAbsence(
                    doctorId,
                    startsAtUtc,
                    endsAtUtc,
                    dto.Reason);

                _dbContext.DoctorAbsences.Add(absence);

                return Success(absence.Id);
            },
            cancellationToken);
    }

    public Task<DoctorAbsenceOperationResult> UpdateAsync(
        Guid absenceId,
        SaveDoctorAbsenceDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteWriteAsync(
            actingUserId,
            async doctors =>
            {
                var absence = await _dbContext.DoctorAbsences
                    .SingleOrDefaultAsync(
                        absence => absence.Id == absenceId,
                        cancellationToken);

                if (absence is null
                    || !CanManageDoctor(
                        doctors,
                        absence.DoctorId,
                        true))
                {
                    return Failure(
                        "Отсъствието не е намерено или промяната не е разрешена.");
                }

                var error = ValidateAndConvert(
                    dto,
                    out var startsAtUtc,
                    out var endsAtUtc);

                if (error is not null)
                {
                    return Failure(error);
                }

                if (absence.IsActive
                    && await HasOverlapAsync(
                        absence.DoctorId,
                        startsAtUtc,
                        endsAtUtc,
                        absence.Id,
                        cancellationToken))
                {
                    return Failure(
                        "Периодът се застъпва с друго активно отсъствие на този лекар.");
                }

                absence.UpdateDetails(
                    startsAtUtc,
                    endsAtUtc,
                    dto.Reason);

                return Success(absence.Id);
            },
            cancellationToken);
    }

    public Task<DoctorAbsenceOperationResult> SetActiveAsync(
        Guid absenceId,
        bool isActive,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteWriteAsync(
            actingUserId,
            async doctors =>
            {
                var absence = await _dbContext.DoctorAbsences
                    .SingleOrDefaultAsync(
                        absence => absence.Id == absenceId,
                        cancellationToken);

                if (absence is null
                    || !CanManageDoctor(
                        doctors,
                        absence.DoctorId,
                        isActive))
                {
                    return Failure(
                        "Отсъствието не е намерено или промяната не е разрешена.");
                }

                if (isActive
                    && await HasOverlapAsync(
                        absence.DoctorId,
                        absence.StartsAtUtc,
                        absence.EndsAtUtc,
                        absence.Id,
                        cancellationToken))
                {
                    return Failure(
                        "Не може да активираш отсъствието, защото се застъпва с друго активно отсъствие.");
                }

                absence.SetActive(isActive);

                return Success(absence.Id);
            },
            cancellationToken);
    }

    private static bool CanManageDoctor(
        IReadOnlyList<DoctorScheduleUserDto> doctors,
        string doctorId,
        bool requireActiveDoctor)
    {
        return doctors.Any(doctor =>
            doctor.DoctorId == doctorId
            && (!requireActiveDoctor || doctor.IsActive));
    }

    private async Task<bool> HasOverlapAsync(
        string doctorId,
        DateTimeOffset startsAtUtc,
        DateTimeOffset endsAtUtc,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.DoctorAbsences
            .Where(absence =>
                absence.IsActive
                && absence.DoctorId == doctorId);

        if (excludedId.HasValue)
        {
            var id = excludedId.Value;

            query = query.Where(absence => absence.Id != id);
        }

        return await query.AnyAsync(
            absence =>
                absence.StartsAtUtc < endsAtUtc
                && absence.EndsAtUtc > startsAtUtc,
            cancellationToken);
    }

    private async Task<DoctorAbsenceOperationResult> ExecuteWriteAsync(
        string actingUserId,
        Func<
            IReadOnlyList<DoctorScheduleUserDto>,
            Task<DoctorAbsenceOperationResult>> operation,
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

            var doctors = await GetDoctorsAsync(
                actingUserId,
                cancellationToken);

            if (doctors.Count == 0)
            {
                await transaction.RollbackAsync(cancellationToken);

                return Failure(
                    "Нямаш достъп до лекарски профил за тази операция.");
            }

            var result = await operation(doctors);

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

    private string? ValidateAndConvert(
        SaveDoctorAbsenceDto? dto,
        out DateTimeOffset startsAtUtc,
        out DateTimeOffset endsAtUtc)
    {
        startsAtUtc = default;
        endsAtUtc = default;

        if (dto is null)
        {
            return "Не са подадени данни за отсъствието.";
        }

        var results = new List<ValidationResult>();

        if (!Validator.TryValidateObject(
            dto,
            new ValidationContext(dto),
            results,
            validateAllProperties: true))
        {
            return results.FirstOrDefault()?.ErrorMessage
                ?? "Невалидни данни за отсъствието.";
        }

        if (!_clinicTimeZone.TryToUtc(
            dto.StartsAtLocal!.Value,
            out startsAtUtc,
            out var startError))
        {
            return "Начало: " + startError;
        }

        if (!_clinicTimeZone.TryToUtc(
            dto.EndsAtLocal!.Value,
            out endsAtUtc,
            out var endError))
        {
            return "Край: " + endError;
        }

        if (startsAtUtc >= endsAtUtc)
        {
            return "Началото на отсъствието трябва да е преди края.";
        }

        return null;
    }

    private DoctorAbsenceDto ToDto(DoctorAbsence absence)
    {
        return new DoctorAbsenceDto
        {
            Id = absence.Id,
            DoctorId = absence.DoctorId,
            StartsAtLocal = _clinicTimeZone.ToLocal(
                absence.StartsAtUtc),
            EndsAtLocal = _clinicTimeZone.ToLocal(
                absence.EndsAtUtc),
            Reason = absence.Reason,
            IsActive = absence.IsActive
        };
    }

    private static DoctorAbsenceOperationResult Success(
        Guid absenceId)
    {
        return new DoctorAbsenceOperationResult
        {
            Succeeded = true,
            AbsenceId = absenceId
        };
    }

    private static DoctorAbsenceOperationResult Failure(
        string error)
    {
        return new DoctorAbsenceOperationResult
        {
            Succeeded = false,
            Error = error
        };
    }
}