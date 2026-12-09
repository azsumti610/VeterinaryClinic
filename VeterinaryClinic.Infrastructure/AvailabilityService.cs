using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Data;

namespace VeterinaryClinic.Infrastructure;

public sealed class AvailabilityService : IAvailabilityService
{
    private const int SlotStepMinutes = 15;

    private readonly ApplicationDbContext _dbContext;
    private readonly ClinicTimeZone _clinicTimeZone;

    public AvailabilityService(
        ApplicationDbContext dbContext,
        ClinicTimeZone clinicTimeZone)
    {
        _dbContext = dbContext;
        _clinicTimeZone = clinicTimeZone;
    }

    public async Task<IReadOnlyList<ClinicServiceDto>> GetServicesAsync(
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await CanReadAsync(actingUserId, cancellationToken))
        {
            return Array.Empty<ClinicServiceDto>();
        }

        return await _dbContext.ClinicServices
            .AsNoTracking()
            .Where(service => service.IsActive)
            .OrderBy(service => service.Name)
            .ThenBy(service => service.Id)
            .Select(service => new ClinicServiceDto
            {
                Id = service.Id,
                Name = service.Name,
                Type = service.Type,
                DurationMinutes = service.DurationMinutes,
                BufferMinutes = service.BufferMinutes,
                IsActive = service.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DoctorScheduleUserDto>> GetDoctorsAsync(
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await CanReadAsync(actingUserId, cancellationToken))
        {
            return Array.Empty<DoctorScheduleUserDto>();
        }

        return await GetActiveDoctorsQuery()
            .OrderBy(doctor => doctor.UserName)
            .ThenBy(doctor => doctor.DoctorId)
            .ToListAsync(cancellationToken);
    }

    public async Task<AvailableSlotsResult> FindAsync(
        FindAvailableSlotsDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await CanReadAsync(actingUserId, cancellationToken))
        {
            return Failure(
                "Нямаш достъп до търсенето на свободни часове.");
        }

        var error = ValidateDto(dto);

        if (error is not null)
        {
            return Failure(error);
        }

        var date = dto.Date!.Value;

        var today = DateOnly.FromDateTime(
            _clinicTimeZone.ToLocal(DateTimeOffset.UtcNow));

        if (date < today)
        {
            return Failure(
                "Не можеш да търсиш свободни часове за минала дата.");
        }

        var service = await _dbContext.ClinicServices
            .AsNoTracking()
            .SingleOrDefaultAsync(
                service =>
                    service.Id == dto.ServiceId
                    && service.IsActive,
                cancellationToken);

        if (service is null)
        {
            return Failure(
                "Избраната услуга не е налична или е неактивна.");
        }

        var doctorId = string.IsNullOrWhiteSpace(dto.DoctorId)
            ? null
            : dto.DoctorId.Trim();

        var doctorsQuery = GetActiveDoctorsQuery();

        if (doctorId is not null)
        {
            doctorsQuery = doctorsQuery.Where(
                doctor => doctor.DoctorId == doctorId);
        }

        var doctors = await doctorsQuery
            .OrderBy(doctor => doctor.UserName)
            .ThenBy(doctor => doctor.DoctorId)
            .ToListAsync(cancellationToken);

        if (doctorId is not null && doctors.Count == 0)
        {
            return Failure(
                "Избраният лекар не е наличен или е неактивен.");
        }

        if (doctors.Count == 0)
        {
            return Success(Array.Empty<AvailableSlotDto>());
        }

        var day = date.DayOfWeek;

        var clinicExceptions = await _dbContext.WorkingHoursExceptions
            .AsNoTracking()
            .Where(item =>
                item.IsActive
                && item.Date == date
                && item.DoctorId == null)
            .ToListAsync(cancellationToken);

        var clinicWeeklyHours = new List<ClinicWorkingHours>();

        if (clinicExceptions.Count == 0)
        {
            clinicWeeklyHours = await _dbContext.ClinicWorkingHours
                .AsNoTracking()
                .Where(hours =>
                    hours.IsActive
                    && hours.Day == day)
                .ToListAsync(cancellationToken);
        }

        if (!TryBuildEffectiveIntervals(
            date,
            clinicWeeklyHours.Select(hours => (
                Start: hours.StartTime,
                End: hours.EndTime)),
            clinicExceptions,
            out var clinicIntervals,
            out error))
        {
            return Failure(error ?? "Невалидно работно време.");
        }

        if (clinicIntervals.Count == 0)
        {
            return Success(Array.Empty<AvailableSlotDto>());
        }

        var doctorIds = doctors
            .Select(doctor => doctor.DoctorId)
            .ToList();

        var doctorWeeklyHours = await _dbContext.DoctorWorkingHours
            .AsNoTracking()
            .Where(hours =>
                hours.IsActive
                && hours.Day == day
                && doctorIds.Contains(hours.DoctorId))
            .ToListAsync(cancellationToken);

        var doctorExceptions = await _dbContext.WorkingHoursExceptions
            .AsNoTracking()
            .Where(item =>
                item.IsActive
                && item.Date == date
                && item.DoctorId != null
                && doctorIds.Contains(item.DoctorId))
            .ToListAsync(cancellationToken);

        var rangeStart = clinicIntervals[0].StartUtc;
        var rangeEnd = clinicIntervals[^1].EndUtc;

        var absences = await _dbContext.DoctorAbsences
            .AsNoTracking()
            .Where(absence =>
                absence.IsActive
                && doctorIds.Contains(absence.DoctorId)
                && absence.StartsAtUtc < rangeEnd
                && absence.EndsAtUtc > rangeStart)
            .ToListAsync(cancellationToken);

        var weeklyByDoctor = doctorWeeklyHours
            .ToLookup(hours => hours.DoctorId);

        var exceptionsByDoctor = doctorExceptions
            .ToLookup(item => item.DoctorId!);

        var absencesByDoctor = absences
            .ToLookup(absence => absence.DoctorId);
        var activeAppointments = await _dbContext.Appointments
    .AsNoTracking()
    .Where(appointment =>
        doctorIds.Contains(appointment.DoctorId)
        && appointment.Status != AppointmentStatus.Cancelled
        && appointment.Status != AppointmentStatus.Rejected
        && appointment.StartsAtUtc < rangeEnd
        && appointment.OccupiedUntilUtc > rangeStart)
    .Select(appointment => new
    {
        appointment.DoctorId,
        appointment.StartsAtUtc,
        appointment.OccupiedUntilUtc
    })
    .ToListAsync(cancellationToken);

        var appointmentsByDoctor = activeAppointments
            .ToLookup(item => item.DoctorId);

        var slots = new List<AvailableSlotDto>();
        var now = DateTimeOffset.UtcNow;

        foreach (var doctor in doctors)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!TryBuildEffectiveIntervals(
                date,
                weeklyByDoctor[doctor.DoctorId].Select(hours => (
                    Start: hours.StartTime,
                    End: hours.EndTime)),
                exceptionsByDoctor[doctor.DoctorId],
                out var doctorIntervals,
                out error))
            {
                return Failure(
                    error ?? "Невалиден лекарски график.");
            }

            var sharedIntervals =
                AvailabilityIntervalCalculator.Intersect(
                    clinicIntervals,
                    doctorIntervals);

            var blockedIntervals = absencesByDoctor[doctor.DoctorId]
     .Select(absence => new AvailabilityInterval(
         absence.StartsAtUtc,
         absence.EndsAtUtc))
     .Concat(
         appointmentsByDoctor[doctor.DoctorId]
             .Select(appointment => new AvailabilityInterval(
                 appointment.StartsAtUtc,
                 appointment.OccupiedUntilUtc)));

            var freeIntervals =
                AvailabilityIntervalCalculator.Subtract(
                    sharedIntervals,
                    blockedIntervals);

            // След добавянето на резервациите тук ще
            // изваждаме и заетостта от активните резервации.

            AddSlots(
                freeIntervals,
                service,
                doctor,
                now,
                slots,
                cancellationToken);
        }

        return Success(
            slots
                .OrderBy(slot => slot.StartsAtUtc)
                .ThenBy(slot => slot.DoctorUserName)
                .ThenBy(slot => slot.DoctorId)
                .ToList());
    }

    private IQueryable<DoctorScheduleUserDto> GetActiveDoctorsQuery()
    {
        return
            from user in _dbContext.Users.AsNoTracking()
            join userRole in _dbContext.UserRoles
                on user.Id equals userRole.UserId
            join role in _dbContext.Roles
                on userRole.RoleId equals role.Id
            where user.IsActive
                  && role.NormalizedName == "DOCTOR"
            select new DoctorScheduleUserDto
            {
                DoctorId = user.Id,
                UserName = user.UserName ?? "(без потребителско име)",
                IsActive = user.IsActive
            };
    }

    private async Task<bool> CanReadAsync(
        string actingUserId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(actingUserId))
        {
            return false;
        }

        return await (
            from user in _dbContext.Users
            join userRole in _dbContext.UserRoles
                on user.Id equals userRole.UserId
            join role in _dbContext.Roles
                on userRole.RoleId equals role.Id
            where user.Id == actingUserId
                  && user.IsActive
                  && (
                      role.NormalizedName == "ADMIN"
                      || role.NormalizedName == "DOCTOR"
                      || role.NormalizedName == "OWNER")
            select user.Id)
            .AnyAsync(cancellationToken);
    }

    private bool TryBuildEffectiveIntervals(
        DateOnly date,
        IEnumerable<(TimeOnly Start, TimeOnly End)> weeklyIntervals,
        IEnumerable<WorkingHoursException> exceptions,
        out IReadOnlyList<AvailabilityInterval> intervals,
        out string? error)
    {
        intervals = Array.Empty<AvailabilityInterval>();
        error = null;

        var overrides = exceptions.ToList();

        if (overrides.Any(item => item.IsClosed))
        {
            return true;
        }

        IEnumerable<(TimeOnly Start, TimeOnly End)> localIntervals =
            overrides.Count > 0
                ? overrides.Select(item => (
                    Start: item.StartTime!.Value,
                    End: item.EndTime!.Value))
                : weeklyIntervals;

        var result = new List<AvailabilityInterval>();

        foreach (var (start, end) in localIntervals)
        {
            if (!_clinicTimeZone.TryToUtc(
                date.ToDateTime(start),
                out var startUtc,
                out var startError))
            {
                error = "Графикът за избраната дата съдържа невалиден местен час. "
                    + startError;

                return false;
            }

            if (!_clinicTimeZone.TryToUtc(
                date.ToDateTime(end),
                out var endUtc,
                out var endError))
            {
                error = "Графикът за избраната дата съдържа невалиден местен час. "
                    + endError;

                return false;
            }

            if (startUtc >= endUtc)
            {
                error = "Графикът съдържа невалиден работен интервал.";

                return false;
            }

            result.Add(new AvailabilityInterval(startUtc, endUtc));
        }

        intervals = AvailabilityIntervalCalculator.Merge(result);

        return true;
    }

    private void AddSlots(
        IEnumerable<AvailabilityInterval> freeIntervals,
        ClinicService service,
        DoctorScheduleUserDto doctor,
        DateTimeOffset now,
        List<AvailableSlotDto> slots,
        CancellationToken cancellationToken)
    {
        var occupiedDuration = TimeSpan.FromMinutes(
            service.DurationMinutes + service.BufferMinutes);

        foreach (var interval in freeIntervals)
        {
            var latestStart = interval.EndUtc - occupiedDuration;

            for (var start = interval.StartUtc;
                 start <= latestStart;
                 start = start.AddMinutes(SlotStepMinutes))
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (start < now)
                {
                    continue;
                }

                var end = start.AddMinutes(service.DurationMinutes);

                var occupiedUntil = start + occupiedDuration;

                slots.Add(new AvailableSlotDto
                {
                    ServiceId = service.Id,
                    DoctorId = doctor.DoctorId,
                    DoctorUserName = doctor.UserName,
                    StartsAtUtc = start,
                    EndsAtUtc = end,
                    OccupiedUntilUtc = occupiedUntil,
                    StartsAtLocal = _clinicTimeZone.ToLocal(start),
                    EndsAtLocal = _clinicTimeZone.ToLocal(end),
                    OccupiedUntilLocal = _clinicTimeZone.ToLocal(
                        occupiedUntil),
                    RequiresApproval = service.RequiresApproval
                });
            }
        }
    }

    private static string? ValidateDto(
        FindAvailableSlotsDto? dto)
    {
        if (dto is null)
        {
            return "Не са подадени данни за търсенето.";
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
                ?? "Невалидни данни за търсенето.";
    }

    private static AvailableSlotsResult Success(
        IReadOnlyList<AvailableSlotDto> slots)
    {
        return new AvailableSlotsResult
        {
            Succeeded = true,
            Slots = slots
        };
    }

    private static AvailableSlotsResult Failure(string error)
    {
        return new AvailableSlotsResult
        {
            Succeeded = false,
            Error = error
        };
    }
}