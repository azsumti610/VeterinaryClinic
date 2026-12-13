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

public sealed class AppointmentService : IAppointmentService
{
    private const int MaxActiveUpcomingAppointmentsPerAnimal = 3;

    private readonly ApplicationDbContext _dbContext;
    private readonly ClinicTimeZone _clinicTimeZone;

    public AppointmentService(
        ApplicationDbContext dbContext,
        ClinicTimeZone clinicTimeZone)
    {
        _dbContext = dbContext;
        _clinicTimeZone = clinicTimeZone;
    }

    public async Task<IReadOnlyList<BookableAnimalDto>>
        GetBookableAnimalsAsync(
            string actingUserId,
            CancellationToken cancellationToken = default)
    {
        var roles = await GetActiveRolesAsync(
            actingUserId,
            cancellationToken);

        if (roles.Contains("ADMIN"))
        {
            return await _dbContext.Animals
                .AsNoTracking()
                .Where(animal => animal.Status == AnimalStatus.Active)
                .OrderBy(animal => animal.Name)
                .ThenBy(animal => animal.Id)
                .Select(animal => new BookableAnimalDto
                {
                    AnimalId = animal.Id,
                    Name = animal.Name,
                    Species = animal.Species
                })
                .ToListAsync(cancellationToken);
        }

        if (!roles.Contains("OWNER"))
        {
            return Array.Empty<BookableAnimalDto>();
        }

        return await (
            from ownership in _dbContext.AnimalOwnerships.AsNoTracking()
            join animal in _dbContext.Animals.AsNoTracking()
                on ownership.AnimalId equals animal.Id
            where ownership.OwnerId == actingUserId
                  && ownership.IsActive
                  && animal.Status == AnimalStatus.Active
            orderby animal.Name, animal.Id
            select new BookableAnimalDto
            {
                AnimalId = animal.Id,
                Name = animal.Name,
                Species = animal.Species
            })
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AppointmentDto>> GetListAsync(
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        var roles = await GetActiveRolesAsync(
            actingUserId,
            cancellationToken);

        if (roles.Count == 0)
        {
            return Array.Empty<AppointmentDto>();
        }

        var isAdmin = roles.Contains("ADMIN");
        var isDoctor = roles.Contains("DOCTOR");
        var isOwner = roles.Contains("OWNER");

        IQueryable<Appointment> query = _dbContext.Appointments.AsNoTracking();

        if (!isAdmin)
        {
            var ownedAnimalIds = isOwner
                ? await _dbContext.AnimalOwnerships
                    .AsNoTracking()
                    .Where(ownership =>
                        ownership.OwnerId == actingUserId
                        && ownership.IsActive)
                    .Select(ownership => ownership.AnimalId)
                    .Distinct()
                    .ToListAsync(cancellationToken)
                : new List<Guid>();

            query = query.Where(appointment =>
                (isDoctor && appointment.DoctorId == actingUserId)
                || (isOwner && ownedAnimalIds.Contains(appointment.AnimalId)));
        }

        var appointments = await query
            .OrderByDescending(appointment => appointment.StartsAtUtc)
            .ThenByDescending(appointment => appointment.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        if (appointments.Count == 0)
        {
            return Array.Empty<AppointmentDto>();
        }

        var animalIds = appointments
            .Select(item => item.AnimalId)
            .Distinct()
            .ToList();

        var userIds = appointments
            .SelectMany(item => new[] { item.DoctorId, item.BookedByUserId })
            .Distinct()
            .ToList();

        var animalNames = await _dbContext.Animals
            .AsNoTracking()
            .Where(animal => animalIds.Contains(animal.Id))
            .ToDictionaryAsync(
                animal => animal.Id,
                animal => animal.Name,
                cancellationToken);

        var userNames = await _dbContext.Users
            .AsNoTracking()
            .Where(user => userIds.Contains(user.Id))
            .ToDictionaryAsync(
                user => user.Id,
                user => user.UserName ?? "(без име)",
                cancellationToken);

        var now = DateTimeOffset.UtcNow;

        return appointments
            .Select(item => MapToDto(
                item,
                animalNames,
                userNames,
                actingUserId,
                isAdmin,
                isDoctor,
                now,
                Array.Empty<AppointmentChangeDto>()))
            .ToList();
    }

    public async Task<AppointmentDto?> GetDetailsAsync(
        Guid appointmentId,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        var roles = await GetActiveRolesAsync(
            actingUserId,
            cancellationToken);

        if (roles.Count == 0)
        {
            return null;
        }

        var appointment = await _dbContext.Appointments
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == appointmentId,
                cancellationToken);

        if (appointment is null)
        {
            return null;
        }

        var isAdmin = roles.Contains("ADMIN");
        var isDoctor = roles.Contains("DOCTOR");

        if (!await CanAccessAppointmentAsync(
            appointment,
            actingUserId,
            roles,
            cancellationToken))
        {
            return null;
        }

        var changes = await _dbContext.AppointmentChanges
            .AsNoTracking()
            .Where(change => change.AppointmentId == appointment.Id)
            .OrderBy(change => change.ChangedAtUtc)
            .ThenBy(change => change.Id)
            .ToListAsync(cancellationToken);

        var userIds = new HashSet<string>
        {
            appointment.DoctorId,
            appointment.BookedByUserId
        };

        foreach (var change in changes)
        {
            userIds.Add(change.ChangedByUserId);
            userIds.Add(change.NewDoctorId);

            if (!string.IsNullOrWhiteSpace(change.PreviousDoctorId))
            {
                userIds.Add(change.PreviousDoctorId);
            }
        }

        var animalNames = await _dbContext.Animals
            .AsNoTracking()
            .Where(animal => animal.Id == appointment.AnimalId)
            .ToDictionaryAsync(
                animal => animal.Id,
                animal => animal.Name,
                cancellationToken);

        var userNames = await _dbContext.Users
            .AsNoTracking()
            .Where(user => userIds.Contains(user.Id))
            .ToDictionaryAsync(
                user => user.Id,
                user => user.UserName ?? "(без име)",
                cancellationToken);

        var historyDtos = changes
            .Select(change => new AppointmentChangeDto
            {
                Id = change.Id,
                Type = change.Type,
                ChangedByUserName = userNames.GetValueOrDefault(
                    change.ChangedByUserId,
                    "(неизвестен)"),
                ChangedAtLocal = _clinicTimeZone.ToLocal(
                    change.ChangedAtUtc),
                Reason = change.Reason,
                PreviousStatus = change.PreviousStatus,
                NewStatus = change.NewStatus,
                PreviousDoctorUserName = change.PreviousDoctorId is null
                    ? null
                    : userNames.GetValueOrDefault(
                        change.PreviousDoctorId,
                        "(неизвестен)"),
                NewDoctorUserName = userNames.GetValueOrDefault(
                    change.NewDoctorId,
                    "(неизвестен)"),
                PreviousStartsAtLocal = change.PreviousStartsAtUtc.HasValue
                    ? _clinicTimeZone.ToLocal(
                        change.PreviousStartsAtUtc.Value)
                    : null,
                NewStartsAtLocal = _clinicTimeZone.ToLocal(
                    change.NewStartsAtUtc)
            })
            .ToList();

        return MapToDto(
            appointment,
            animalNames,
            userNames,
            actingUserId,
            isAdmin,
            isDoctor,
            DateTimeOffset.UtcNow,
            historyDtos);
    }

    public Task<AppointmentOperationResult> CreateAsync(
        CreateAppointmentDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteLockedWriteAsync(
            async () =>
            {
                var roles = await GetActiveRolesAsync(
                    actingUserId,
                    cancellationToken);

                var validationError = ValidateDto(dto);

                if (validationError is not null)
                {
                    return Failure(validationError);
                }

                if (!await CanBookForAnimalAsync(
                    dto.AnimalId,
                    actingUserId,
                    roles,
                    cancellationToken))
                {
                    return Failure(
                        "Нямаш право да запазваш час за това животно или профилът му не е активен.");
                }

                if (!_clinicTimeZone.TryToUtc(
                    dto.StartsAtLocal!.Value,
                    out var startsAtUtc,
                    out var timeError))
                {
                    return Failure(timeError ?? "Невалиден начален час.");
                }

                var now = DateTimeOffset.UtcNow;

                if (startsAtUtc <= now)
                {
                    return Failure(
                        "Резервацията трябва да започва в бъдещето.");
                }

                var service = await _dbContext.ClinicServices
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        item => item.Id == dto.ServiceId && item.IsActive,
                        cancellationToken);

                if (service is null)
                {
                    return Failure(
                        "Избраната услуга не е налична или е неактивна.");
                }

                var doctorId = dto.DoctorId.Trim();

                if (!await IsActiveDoctorAsync(doctorId, cancellationToken))
                {
                    return Failure(
                        "Избраният лекар не е наличен или е неактивен.");
                }

                var occupiedUntilUtc = startsAtUtc.AddMinutes(
                    service.DurationMinutes + service.BufferMinutes);

                var slotError = await ValidateSlotAvailabilityAsync(
                    doctorId,
                    dto.AnimalId,
                    startsAtUtc,
                    occupiedUntilUtc,
                    excludedAppointmentId: null,
                    cancellationToken);

                if (slotError is not null)
                {
                    return Failure(slotError);
                }

                var activeUpcomingCount = await _dbContext.Appointments
                    .CountAsync(
                        item =>
                            item.AnimalId == dto.AnimalId
                            && (item.Status == AppointmentStatus.PendingApproval
                                || item.Status == AppointmentStatus.Confirmed)
                            && item.StartsAtUtc > now,
                        cancellationToken);

                if (activeUpcomingCount >= MaxActiveUpcomingAppointmentsPerAnimal)
                {
                    return Failure(
                        $"Животното вече има максималния брой ({MaxActiveUpcomingAppointmentsPerAnimal}) активни предстоящи резервации.");
                }

                var appointment = new Appointment(
                    animalId: dto.AnimalId,
                    doctorId: doctorId,
                    service: service,
                    startsAtUtc: startsAtUtc,
                    bookedByUserId: actingUserId,
                    createdAtUtc: now);

                var initialReason = string.IsNullOrWhiteSpace(dto.Notes)
                    ? "Създадена резервация."
                    : dto.Notes.Trim();

                var change = new AppointmentChange(
                    type: AppointmentChangeType.Created,
                    before: null,
                    after: new AppointmentSnapshot(appointment),
                    changedByUserId: actingUserId,
                    changedAtUtc: now,
                    reason: initialReason);

                _dbContext.Appointments.Add(appointment);
                _dbContext.AppointmentChanges.Add(change);
                var localStart = _clinicTimeZone.ToLocal(appointment.StartsAtUtc);
                await AddAppointmentNotificationsAsync(
                    appointment,
                    "Нова резервация",
                    $"Записана е резервация за {appointment.ServiceNameSnapshot} на {localStart:dd.MM.yyyy HH:mm}.",
                    actingUserId,
                    now,
                    cancellationToken);

                return Success(appointment.Id);
            },
            cancellationToken);
    }

    public Task<AppointmentOperationResult> ApproveAsync(
        Guid appointmentId,
        string reason,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteLockedWriteAsync(
            async () =>
            {
                var reasonError = ValidateReason(reason);
                if (reasonError is not null)
                {
                    return Failure(reasonError);
                }

                var roles = await GetActiveRolesAsync(
                    actingUserId,
                    cancellationToken);

                var appointment = await _dbContext.Appointments
                    .SingleOrDefaultAsync(
                        item => item.Id == appointmentId,
                        cancellationToken);

                if (appointment is null
                    || !CanApproveOrReject(appointment, actingUserId, roles))
                {
                    return Failure(
                        "Резервацията не е намерена или нямаш право да я одобряваш.");
                }

                if (!await IsActiveDoctorAsync(
                    appointment.DoctorId,
                    cancellationToken))
                {
                    return Failure(
                        "Назначеният лекар вече не е активен. Премести резервацията при друг лекар.");
                }

                var slotError = await ValidateSlotAvailabilityAsync(
                    appointment.DoctorId,
                    appointment.AnimalId,
                    appointment.StartsAtUtc,
                    appointment.OccupiedUntilUtc,
                    excludedAppointmentId: appointment.Id,
                    cancellationToken);

                if (slotError is not null)
                {
                    return Failure(slotError);
                }

                var now = DateTimeOffset.UtcNow;
                var before = new AppointmentSnapshot(appointment);

                try
                {
                    appointment.Approve(now);
                }
                catch (InvalidOperationException ex)
                {
                    return Failure(ex.Message);
                }

                var change = new AppointmentChange(
                    type: AppointmentChangeType.Approved,
                    before: before,
                    after: new AppointmentSnapshot(appointment),
                    changedByUserId: actingUserId,
                    changedAtUtc: now,
                    reason: reason.Trim());

                _dbContext.AppointmentChanges.Add(change);

                var localStart = _clinicTimeZone.ToLocal(appointment.StartsAtUtc);
                await AddAppointmentNotificationsAsync(
                    appointment,
                    "Одобрена резервация",
                    $"Резервацията за {appointment.ServiceNameSnapshot} на {localStart:dd.MM.yyyy HH:mm} е одобрена.",
                    actingUserId,
                    now,
                    cancellationToken);

                return Success(appointment.Id);
            },
            cancellationToken);
    }

    public Task<AppointmentOperationResult> RejectAsync(
        Guid appointmentId,
        string reason,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteLockedWriteAsync(
            async () =>
            {
                var reasonError = ValidateReason(reason);
                if (reasonError is not null)
                {
                    return Failure(reasonError);
                }

                var roles = await GetActiveRolesAsync(
                    actingUserId,
                    cancellationToken);

                var appointment = await _dbContext.Appointments
                    .SingleOrDefaultAsync(
                        item => item.Id == appointmentId,
                        cancellationToken);

                if (appointment is null
                    || !CanApproveOrReject(appointment, actingUserId, roles))
                {
                    return Failure(
                        "Резервацията не е намерена или нямаш право да я отказваш.");
                }

                var now = DateTimeOffset.UtcNow;
                var before = new AppointmentSnapshot(appointment);

                try
                {
                    appointment.Reject(now);
                }
                catch (InvalidOperationException ex)
                {
                    return Failure(ex.Message);
                }

                var change = new AppointmentChange(
                    type: AppointmentChangeType.Rejected,
                    before: before,
                    after: new AppointmentSnapshot(appointment),
                    changedByUserId: actingUserId,
                    changedAtUtc: now,
                    reason: reason.Trim());

                _dbContext.AppointmentChanges.Add(change);

                var localStart = _clinicTimeZone.ToLocal(appointment.StartsAtUtc);
                await AddAppointmentNotificationsAsync(
                    appointment,
                    "Отказана резервация",
                    $"Заявката за {appointment.ServiceNameSnapshot} на {localStart:dd.MM.yyyy HH:mm} беше отказана. Причина: {reason.Trim()}",
                    actingUserId,
                    now,
                    cancellationToken);

                return Success(appointment.Id);
            },
            cancellationToken);
    }

    public Task<AppointmentOperationResult> CancelAsync(
        Guid appointmentId,
        string reason,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteLockedWriteAsync(
            async () =>
            {
                var reasonError = ValidateReason(reason);
                if (reasonError is not null)
                {
                    return Failure(reasonError);
                }

                var roles = await GetActiveRolesAsync(
                    actingUserId,
                    cancellationToken);

                var appointment = await _dbContext.Appointments
                    .SingleOrDefaultAsync(
                        item => item.Id == appointmentId,
                        cancellationToken);

                if (appointment is null
                    || !await CanAccessAppointmentAsync(
                        appointment,
                        actingUserId,
                        roles,
                        cancellationToken))
                {
                    return Failure(
                        "Резервацията не е намерена или нямаш право да я отменяш.");
                }

                var now = DateTimeOffset.UtcNow;
                var before = new AppointmentSnapshot(appointment);

                try
                {
                    appointment.Cancel(now);
                }
                catch (InvalidOperationException ex)
                {
                    return Failure(ex.Message);
                }

                var change = new AppointmentChange(
                    type: AppointmentChangeType.Cancelled,
                    before: before,
                    after: new AppointmentSnapshot(appointment),
                    changedByUserId: actingUserId,
                    changedAtUtc: now,
                    reason: reason.Trim());

                _dbContext.AppointmentChanges.Add(change);

                var localStart = _clinicTimeZone.ToLocal(appointment.StartsAtUtc);
                await AddAppointmentNotificationsAsync(
                    appointment,
                    "Отменена резервация",
                    $"Резервацията за {appointment.ServiceNameSnapshot} на {localStart:dd.MM.yyyy HH:mm} е отменена. Причина: {reason.Trim()}",
                    actingUserId,
                    now,
                    cancellationToken);

                return Success(appointment.Id);
            },
            cancellationToken);
    }
    public Task<AppointmentOperationResult> DeleteAsync(
    Guid appointmentId,
    string actingUserId,
    CancellationToken cancellationToken = default)
    {
        return ExecuteLockedWriteAsync(
            async () =>
            {
                var roles = await GetActiveRolesAsync(
                    actingUserId,
                    cancellationToken);

                var appointment = await _dbContext.Appointments
                    .SingleOrDefaultAsync(
                        item => item.Id == appointmentId,
                        cancellationToken);

                if (appointment is null ||
                    !await CanAccessAppointmentAsync(
                        appointment,
                        actingUserId,
                        roles,
                        cancellationToken))
                {
                    return Failure(
                        "Резервацията не е намерена или нямаш право да я изтриеш.");
                }

                // Не позволяваме изтриване, ако има свързано посещение.
                var hasVisit = await _dbContext.Visits
                    .AnyAsync(
                        visit => visit.AppointmentId == appointmentId,
                        cancellationToken);

                if (hasVisit)
                {
                    return Failure(
                        "Резервацията не може да бъде изтрита, защото има свързано медицинско посещение.");
                }

                // Изтриваме историята на промените по резервацията.
                var changes = await _dbContext.AppointmentChanges
                    .Where(change => change.AppointmentId == appointmentId)
                    .ToListAsync(cancellationToken);

                _dbContext.AppointmentChanges.RemoveRange(changes);

                // Изтриваме самата резервация.
                _dbContext.Appointments.Remove(appointment);

                return Success(appointmentId);
            },
            cancellationToken);
    }

    public Task<AppointmentOperationResult> RescheduleAsync(
        Guid appointmentId,
        RescheduleAppointmentDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteLockedWriteAsync(
            async () =>
            {
                var validationError = ValidateDto(dto);
                if (validationError is not null)
                {
                    return Failure(validationError);
                }

                var roles = await GetActiveRolesAsync(
                    actingUserId,
                    cancellationToken);

                var appointment = await _dbContext.Appointments
                    .SingleOrDefaultAsync(
                        item => item.Id == appointmentId,
                        cancellationToken);

                if (appointment is null
                    || !await CanAccessAppointmentAsync(
                        appointment,
                        actingUserId,
                        roles,
                        cancellationToken))
                {
                    return Failure(
                        "Резервацията не е намерена или нямаш право да я преместваш.");
                }

                if (!_clinicTimeZone.TryToUtc(
                    dto.StartsAtLocal!.Value,
                    out var newStartsAtUtc,
                    out var timeError))
                {
                    return Failure(timeError ?? "Невалиден нов начален час.");
                }

                var newDoctorId = dto.DoctorId.Trim();

                if (!await IsActiveDoctorAsync(newDoctorId, cancellationToken))
                {
                    return Failure(
                        "Избраният лекар не е наличен или е неактивен.");
                }

                var newOccupiedUntilUtc = newStartsAtUtc.AddMinutes(
                    appointment.DurationMinutesSnapshot
                    + appointment.BufferMinutesSnapshot);

                var slotError = await ValidateSlotAvailabilityAsync(
                    newDoctorId,
                    appointment.AnimalId,
                    newStartsAtUtc,
                    newOccupiedUntilUtc,
                    excludedAppointmentId: appointment.Id,
                    cancellationToken);

                if (slotError is not null)
                {
                    return Failure(slotError);
                }

                var now = DateTimeOffset.UtcNow;
                var before = new AppointmentSnapshot(appointment);

                try
                {
                    appointment.Reschedule(
                        newDoctorId,
                        newStartsAtUtc,
                        now);
                }
                catch (Exception ex)
                    when (ex is InvalidOperationException
                          or ArgumentException)
                {
                    return Failure(ex.Message);
                }

                var change = new AppointmentChange(
                    type: AppointmentChangeType.Rescheduled,
                    before: before,
                    after: new AppointmentSnapshot(appointment),
                    changedByUserId: actingUserId,
                    changedAtUtc: now,
                    reason: dto.Reason.Trim());

                _dbContext.AppointmentChanges.Add(change);

                var localStart = _clinicTimeZone.ToLocal(appointment.StartsAtUtc);
                await AddAppointmentNotificationsAsync(
                    appointment,
                    "Преместена резервация",
                    $"Резервацията за {appointment.ServiceNameSnapshot} е преместена за {localStart:dd.MM.yyyy HH:mm}. Причина: {dto.Reason.Trim()}",
                    actingUserId,
                    now,
                    cancellationToken);

                return Success(appointment.Id);
            },
            cancellationToken);
    }
    private async Task<string?> ValidateSlotAvailabilityAsync(
    string doctorId,
    Guid animalId,
    DateTimeOffset startsAtUtc,
    DateTimeOffset occupiedUntilUtc,
    Guid? excludedAppointmentId,
    CancellationToken cancellationToken)
    {
        var startLocal = _clinicTimeZone.ToLocal(startsAtUtc);
        var endLocal = _clinicTimeZone.ToLocal(occupiedUntilUtc);

        var date = DateOnly.FromDateTime(startLocal);

        if (DateOnly.FromDateTime(endLocal) != date
            && endLocal.TimeOfDay != TimeSpan.Zero)
        {
            return "Резервацията и буферът ѝ трябва да се побират в рамките на един работен ден.";
        }

        var day = date.DayOfWeek;

        var clinicExceptions = await _dbContext.WorkingHoursExceptions
            .AsNoTracking()
            .Where(item =>
                item.IsActive
                && item.Date == date
                && item.DoctorId == null)
            .ToListAsync(cancellationToken);

        var clinicWeekly = clinicExceptions.Count == 0
            ? await _dbContext.ClinicWorkingHours
                .AsNoTracking()
                .Where(item => item.IsActive && item.Day == day)
                .ToListAsync(cancellationToken)
            : new List<ClinicWorkingHours>();

        if (!TryBuildEffectiveIntervals(
            date,
            clinicWeekly.Select(h => (h.StartTime, h.EndTime)),
            clinicExceptions,
            out var clinicIntervals,
            out var error))
        {
            return error ?? "Невалидно работно време на клиниката.";
        }

        var doctorExceptions = await _dbContext.WorkingHoursExceptions
            .AsNoTracking()
            .Where(item =>
                item.IsActive
                && item.Date == date
                && item.DoctorId == doctorId)
            .ToListAsync(cancellationToken);

        var doctorWeekly = doctorExceptions.Count == 0
            ? await _dbContext.DoctorWorkingHours
                .AsNoTracking()
                .Where(item =>
                    item.IsActive
                    && item.Day == day
                    && item.DoctorId == doctorId)
                .ToListAsync(cancellationToken)
            : new List<DoctorWorkingHours>();

        if (!TryBuildEffectiveIntervals(
            date,
            doctorWeekly.Select(h => (h.StartTime, h.EndTime)),
            doctorExceptions,
            out var doctorIntervals,
            out error))
        {
            return error ?? "Невалиден лекарски график.";
        }

        var sharedIntervals = AvailabilityIntervalCalculator.Intersect(
            clinicIntervals,
            doctorIntervals);

        var absences = await _dbContext.DoctorAbsences
            .AsNoTracking()
            .Where(absence =>
                absence.IsActive
                && absence.DoctorId == doctorId
                && absence.StartsAtUtc < occupiedUntilUtc
                && absence.EndsAtUtc > startsAtUtc)
            .ToListAsync(cancellationToken);

        var doctorAppointmentsQuery = _dbContext.Appointments
            .AsNoTracking()
            .Where(item =>
                item.DoctorId == doctorId
                && item.Status != AppointmentStatus.Cancelled
                && item.Status != AppointmentStatus.Rejected
                && item.StartsAtUtc < occupiedUntilUtc
                && item.OccupiedUntilUtc > startsAtUtc);

        if (excludedAppointmentId.HasValue)
        {
            var id = excludedAppointmentId.Value;
            doctorAppointmentsQuery = doctorAppointmentsQuery
                .Where(item => item.Id != id);
        }

        var doctorAppointments = await doctorAppointmentsQuery
            .Select(item => new { item.StartsAtUtc, item.OccupiedUntilUtc })
            .ToListAsync(cancellationToken);

        var blocked = absences
            .Select(a => new AvailabilityInterval(a.StartsAtUtc, a.EndsAtUtc))
            .Concat(doctorAppointments.Select(
                a => new AvailabilityInterval(
                    a.StartsAtUtc,
                    a.OccupiedUntilUtc)));

        var freeIntervals = AvailabilityIntervalCalculator.Subtract(
            sharedIntervals,
            blocked);

        var fitsInFreeInterval = freeIntervals.Any(interval =>
            interval.StartUtc <= startsAtUtc
            && interval.EndUtc >= occupiedUntilUtc);

        if (!fitsInFreeInterval)
        {
            return "Избраният час вече не е свободен или е извън работното време на лекаря.";
        }

        var animalConflictQuery = _dbContext.Appointments
            .AsNoTracking()
            .Where(item =>
                item.AnimalId == animalId
                && item.Status != AppointmentStatus.Cancelled
                && item.Status != AppointmentStatus.Rejected
                && item.StartsAtUtc < occupiedUntilUtc
                && item.OccupiedUntilUtc > startsAtUtc);

        if (excludedAppointmentId.HasValue)
        {
            var id = excludedAppointmentId.Value;
            animalConflictQuery = animalConflictQuery
                .Where(item => item.Id != id);
        }

        if (await animalConflictQuery.AnyAsync(cancellationToken))
        {
            return "Животното вече има друга резервация в този часови интервал.";
        }

        return null;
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

        var localIntervals = overrides.Count > 0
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
                    out var startError)
                || !_clinicTimeZone.TryToUtc(
                    date.ToDateTime(end),
                    out var endUtc,
                    out var endError))
            {
                error = "Графикът за избраната дата съдържа невалиден местен час.";
                return false;
            }

            if (startUtc < endUtc)
            {
                result.Add(new AvailabilityInterval(startUtc, endUtc));
            }
        }

        intervals = AvailabilityIntervalCalculator.Merge(result);
        return true;
    }

    private async Task<HashSet<string>> GetActiveRolesAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }

        var roles = await (
            from user in _dbContext.Users.AsNoTracking()
            join userRole in _dbContext.UserRoles.AsNoTracking()
                on user.Id equals userRole.UserId
            join role in _dbContext.Roles.AsNoTracking()
                on userRole.RoleId equals role.Id
            where user.Id == userId
                  && user.IsActive
                  && role.NormalizedName != null
            select role.NormalizedName!)
            .ToListAsync(cancellationToken);

        return new HashSet<string>(roles, StringComparer.Ordinal);
    }

    private async Task<bool> IsActiveDoctorAsync(
        string doctorId,
        CancellationToken cancellationToken)
    {
        var roles = await GetActiveRolesAsync(doctorId, cancellationToken);
        return roles.Contains("DOCTOR");
    }

    private async Task<bool> CanBookForAnimalAsync(
        Guid animalId,
        string actingUserId,
        HashSet<string> roles,
        CancellationToken cancellationToken)
    {
        var isActiveAnimal = await _dbContext.Animals
            .AsNoTracking()
            .AnyAsync(
                animal =>
                    animal.Id == animalId
                    && animal.Status == AnimalStatus.Active,
                cancellationToken);

        if (!isActiveAnimal)
        {
            return false;
        }

        if (roles.Contains("ADMIN"))
        {
            return true;
        }

        if (!roles.Contains("OWNER"))
        {
            return false;
        }

        return await _dbContext.AnimalOwnerships
            .AsNoTracking()
            .AnyAsync(
                ownership =>
                    ownership.AnimalId == animalId
                    && ownership.OwnerId == actingUserId
                    && ownership.IsActive,
                cancellationToken);
    }

    private async Task<bool> CanAccessAppointmentAsync(
        Appointment appointment,
        string actingUserId,
        HashSet<string> roles,
        CancellationToken cancellationToken)
    {
        if (roles.Contains("ADMIN"))
        {
            return true;
        }

        if (roles.Contains("DOCTOR")
            && appointment.DoctorId == actingUserId)
        {
            return true;
        }

        if (roles.Contains("OWNER"))
        {
            return await _dbContext.AnimalOwnerships
                .AsNoTracking()
                .AnyAsync(
                    ownership =>
                        ownership.AnimalId == appointment.AnimalId
                        && ownership.OwnerId == actingUserId
                        && ownership.IsActive,
                    cancellationToken);
        }

        return false;
    }

    private static bool CanApproveOrReject(
        Appointment appointment,
        string actingUserId,
        HashSet<string> roles)
    {
        if (roles.Contains("ADMIN"))
        {
            return true;
        }

        return roles.Contains("DOCTOR")
            && appointment.DoctorId == actingUserId;
    }

    private async Task<AppointmentOperationResult> ExecuteLockedWriteAsync(
        Func<Task<AppointmentOperationResult>> operation,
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
                    THROW 51001, N'Booking lock unavailable.', 1;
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
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            _dbContext.ChangeTracker.Clear();

            return Failure(
                "Часът току-що беше зает от друга заявка. Избери друг свободен час.");
        }
    }

    private AppointmentDto MapToDto(
        Appointment appointment,
        Dictionary<Guid, string> animalNames,
        Dictionary<string, string> userNames,
        string actingUserId,
        bool isAdmin,
        bool isDoctor,
        DateTimeOffset now,
        IReadOnlyList<AppointmentChangeDto> history)
    {
        var canApprove = appointment.Status == AppointmentStatus.PendingApproval
            && (isAdmin || (isDoctor && appointment.DoctorId == actingUserId));

        var canModify =
            (appointment.Status == AppointmentStatus.PendingApproval
             || appointment.Status == AppointmentStatus.Confirmed)
            && appointment.StartsAtUtc > now;

        return new AppointmentDto
        {
            Id = appointment.Id,
            AnimalId = appointment.AnimalId,
            AnimalName = animalNames.GetValueOrDefault(
                appointment.AnimalId,
                "(неизвестно животно)"),
            DoctorId = appointment.DoctorId,
            DoctorUserName = userNames.GetValueOrDefault(
                appointment.DoctorId,
                "(неизвестен лекар)"),
            ServiceId = appointment.ServiceId,
            ServiceName = appointment.ServiceNameSnapshot,
            ServiceType = appointment.ServiceTypeSnapshot,
            DurationMinutes = appointment.DurationMinutesSnapshot,
            BufferMinutes = appointment.BufferMinutesSnapshot,
            StartsAtLocal = _clinicTimeZone.ToLocal(appointment.StartsAtUtc),
            EndsAtLocal = _clinicTimeZone.ToLocal(appointment.EndsAtUtc),
            OccupiedUntilLocal = _clinicTimeZone.ToLocal(
                appointment.OccupiedUntilUtc),
            CreatedAtLocal = _clinicTimeZone.ToLocal(appointment.CreatedAtUtc),
            Status = appointment.Status,
            BookedByUserName = userNames.GetValueOrDefault(
                appointment.BookedByUserId,
                "(неизвестен)"),
            CanApproveOrReject = canApprove,
            CanCancelOrReschedule = canModify,
            History = history
        };
    }
    private async Task AddAppointmentNotificationsAsync(
    Appointment appointment,
    string title,
    string message,
    string actingUserId,
    DateTimeOffset now,
    CancellationToken cancellationToken)
    {
        var ownerIds = await _dbContext.AnimalOwnerships
            .AsNoTracking()
            .Where(o => o.AnimalId == appointment.AnimalId && o.IsActive)
            .Select(o => o.OwnerId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var recipients = new HashSet<string>(ownerIds, StringComparer.Ordinal)
        {
            appointment.DoctorId
        };

        recipients.Remove(actingUserId);

        foreach (var recipientId in recipients)
        {
            if (string.IsNullOrWhiteSpace(recipientId))
            {
                continue;
            }

            _dbContext.Notifications.Add(new Notification(
                userId: recipientId,
                title: title,
                message: message,
                createdAtUtc: now,
                relatedAppointmentId: appointment.Id));
        }
    }

    private static string? ValidateDto<T>(T? dto)
    {
        if (dto is null)
        {
            return "Не са подадени данни.";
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
                ?? "Невалидни данни.";
    }

    private static string? ValidateReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return "Причината е задължителна.";
        }

        if (reason.Trim().Length > 1000)
        {
            return "Причината може да бъде до 1000 символа.";
        }

        return null;
    }

    private static AppointmentOperationResult Success(Guid appointmentId)
    {
        return new AppointmentOperationResult
        {
            Succeeded = true,
            AppointmentId = appointmentId
        };
    }

    private static AppointmentOperationResult Failure(string error)
    {
        return new AppointmentOperationResult
        {
            Succeeded = false,
            Error = error
        };
    }
}