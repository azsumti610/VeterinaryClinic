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

public sealed class VisitService : IVisitService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ClinicTimeZone _clinicTimeZone;

    public VisitService(
        ApplicationDbContext dbContext,
        ClinicTimeZone clinicTimeZone)
    {
        _dbContext = dbContext;
        _clinicTimeZone = clinicTimeZone;
    }
    public async Task<IReadOnlyList<BookableAnimalDto>> GetActiveAnimalsAsync(
    string actingUserId,
    CancellationToken cancellationToken = default)
    {
        var roles = await GetActiveRolesAsync(
            actingUserId,
            cancellationToken);

        if (!roles.Contains("ADMIN") && !roles.Contains("DOCTOR"))
        {
            return Array.Empty<BookableAnimalDto>();
        }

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

    public async Task<IReadOnlyList<VisitDto>> GetListAsync(
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        var roles = await GetActiveRolesAsync(
            actingUserId,
            cancellationToken);

        if (roles.Count == 0)
        {
            return Array.Empty<VisitDto>();
        }

        var isAdmin = roles.Contains("ADMIN");
        var isDoctor = roles.Contains("DOCTOR");
        var isOwner = roles.Contains("OWNER");

        IQueryable<Visit> query = _dbContext.Visits.AsNoTracking();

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

            query = query.Where(visit =>
                (isDoctor && visit.DoctorId == actingUserId)
                || (isOwner && ownedAnimalIds.Contains(visit.AnimalId)));
        }

        var visits = await query
            .OrderByDescending(visit => visit.StartedAtUtc)
            .ToListAsync(cancellationToken);

        if (visits.Count == 0)
        {
            return Array.Empty<VisitDto>();
        }

        var animalIds = visits
            .Select(v => v.AnimalId)
            .Distinct()
            .ToList();

        var doctorIds = visits
            .Select(v => v.DoctorId)
            .Distinct()
            .ToList();

        var animalNames = await _dbContext.Animals
            .AsNoTracking()
            .Where(animal => animalIds.Contains(animal.Id))
            .ToDictionaryAsync(
                animal => animal.Id,
                animal => animal.Name,
                cancellationToken);

        var doctorNames = await _dbContext.Users
            .AsNoTracking()
            .Where(user => doctorIds.Contains(user.Id))
            .ToDictionaryAsync(
                user => user.Id,
                user => user.UserName ?? "(без име)",
                cancellationToken);

        return visits
            .Select(visit => MapToDto(
                visit,
                animalNames,
                doctorNames,
                actingUserId,
                isAdmin,
                isDoctor))
            .ToList();
    }

    public async Task<VisitDto?> GetByIdAsync(
        Guid visitId,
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

        var visit = await _dbContext.Visits
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == visitId,
                cancellationToken);

        if (visit is null
            || !await CanAccessVisitAsync(
                visit,
                actingUserId,
                roles,
                cancellationToken))
        {
            return null;
        }

        var animalNames = await _dbContext.Animals
            .AsNoTracking()
            .Where(animal => animal.Id == visit.AnimalId)
            .ToDictionaryAsync(
                animal => animal.Id,
                animal => animal.Name,
                cancellationToken);

        var doctorNames = await _dbContext.Users
            .AsNoTracking()
            .Where(user => user.Id == visit.DoctorId)
            .ToDictionaryAsync(
                user => user.Id,
                user => user.UserName ?? "(без име)",
                cancellationToken);

        return MapToDto(
            visit,
            animalNames,
            doctorNames,
            actingUserId,
            roles.Contains("ADMIN"),
            roles.Contains("DOCTOR"));
    }

    public async Task<Guid?> GetVisitIdByAppointmentAsync(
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

        var visit = await _dbContext.Visits
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.AppointmentId == appointmentId,
                cancellationToken);

        if (visit is null
            || !await CanAccessVisitAsync(
                visit,
                actingUserId,
                roles,
                cancellationToken))
        {
            return null;
        }

        return visit.Id;
    }

    public Task<VisitOperationResult> MarkAppointmentArrivedAsync(
        Guid appointmentId,
        string reason,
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

                if (appointment is null
                    || !CanManageAppointmentWorkflow(
                        appointment,
                        actingUserId,
                        roles))
                {
                    return Failure(
                        "Резервацията не е намерена или нямаш право за това действие.");
                }

                var now = DateTimeOffset.UtcNow;
                var before = new AppointmentSnapshot(appointment);

                try
                {
                    appointment.MarkArrived(now);
                }
                catch (InvalidOperationException ex)
                {
                    return Failure(ex.Message);
                }

                var finalReason = string.IsNullOrWhiteSpace(reason)
                    ? "Пациентът пристигна."
                    : reason.Trim();

                if (finalReason.Length > 1000)
                {
                    return Failure("Причината може да бъде до 1000 символа.");
                }

                var change = new AppointmentChange(
                    type: AppointmentChangeType.Arrived,
                    before: before,
                    after: new AppointmentSnapshot(appointment),
                    changedByUserId: actingUserId,
                    changedAtUtc: now,
                    reason: finalReason);

                _dbContext.AppointmentChanges.Add(change);

                return Success(null);
            },
            cancellationToken);
    }

    public Task<VisitOperationResult> MarkAppointmentNoShowAsync(
        Guid appointmentId,
        string reason,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteLockedWriteAsync(
            async () =>
            {
                if (string.IsNullOrWhiteSpace(reason)
                    || reason.Trim().Length > 1000)
                {
                    return Failure(
                        "Причината за неявяване е задължителна и може да е до 1000 символа.");
                }

                var roles = await GetActiveRolesAsync(
                    actingUserId,
                    cancellationToken);

                var appointment = await _dbContext.Appointments
                    .SingleOrDefaultAsync(
                        item => item.Id == appointmentId,
                        cancellationToken);

                if (appointment is null
                    || !CanManageAppointmentWorkflow(
                        appointment,
                        actingUserId,
                        roles))
                {
                    return Failure(
                        "Резервацията не е намерена или нямаш право за това действие.");
                }

                var now = DateTimeOffset.UtcNow;
                var before = new AppointmentSnapshot(appointment);

                try
                {
                    appointment.MarkNoShow(now);
                }
                catch (InvalidOperationException ex)
                {
                    return Failure(ex.Message);
                }

                var change = new AppointmentChange(
                    type: AppointmentChangeType.NoShow,
                    before: before,
                    after: new AppointmentSnapshot(appointment),
                    changedByUserId: actingUserId,
                    changedAtUtc: now,
                    reason: reason.Trim());

                _dbContext.AppointmentChanges.Add(change);

                return Success(null);
            },
            cancellationToken);
    }
    public Task<VisitOperationResult> StartScheduledVisitAsync(
    Guid appointmentId,
    StartScheduledVisitDto dto,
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
                    || !CanManageAppointmentWorkflow(
                        appointment,
                        actingUserId,
                        roles))
                {
                    return Failure(
                        "Резервацията не е намерена или нямаш право да започнеш посещение.");
                }

                var alreadyExists = await _dbContext.Visits
                    .AsNoTracking()
                    .AnyAsync(
                        item => item.AppointmentId == appointment.Id,
                        cancellationToken);

                if (alreadyExists)
                {
                    return Failure(
                        "За тази резервация вече има започнато посещение.");
                }

                var now = DateTimeOffset.UtcNow;
                var before = new AppointmentSnapshot(appointment);

                try
                {
                    appointment.StartVisit(now);
                }
                catch (InvalidOperationException ex)
                {
                    return Failure(ex.Message);
                }

                var calculatedDelay = Math.Max(
                    0,
                    (int)Math.Floor((now - appointment.StartsAtUtc).TotalMinutes));

                var delayMinutes = dto.ArrivalDelayMinutes ?? calculatedDelay;

                var visit = new Visit(
                    animalId: appointment.AnimalId,
                    doctorId: appointment.DoctorId,
                    type: VisitType.Scheduled,
                    chiefComplaint: dto.ChiefComplaint,
                    startedAtUtc: now,
                    appointmentId: appointment.Id,
                    arrivalDelayMinutes: delayMinutes);

                var change = new AppointmentChange(
                    type: AppointmentChangeType.VisitStarted,
                    before: before,
                    after: new AppointmentSnapshot(appointment),
                    changedByUserId: actingUserId,
                    changedAtUtc: now,
                    reason: "Започнато посещение.");

                _dbContext.Visits.Add(visit);
                _dbContext.AppointmentChanges.Add(change);

                return Success(visit.Id);
            },
            cancellationToken);
    }

    public Task<VisitOperationResult> StartEmergencyVisitAsync(
        StartEmergencyVisitDto dto,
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

                var isAdmin = roles.Contains("ADMIN");
                var isDoctor = roles.Contains("DOCTOR");

                if (!isAdmin && !isDoctor)
                {
                    return Failure(
                        "Само активен лекар или администратор може да регистрира спешен прием.");
                }

                var doctorId = isAdmin
                    ? dto.DoctorId?.Trim()
                    : actingUserId;

                if (string.IsNullOrWhiteSpace(doctorId))
                {
                    return Failure("Избери лекар за спешния прием.");
                }

                var doctorRoles = await GetActiveRolesAsync(
                    doctorId,
                    cancellationToken);

                if (!doctorRoles.Contains("DOCTOR"))
                {
                    return Failure("Избраният лекар не е активен.");
                }

                var isActiveAnimal = await _dbContext.Animals
                    .AsNoTracking()
                    .AnyAsync(
                        animal =>
                            animal.Id == dto.AnimalId
                            && animal.Status == AnimalStatus.Active,
                        cancellationToken);

                if (!isActiveAnimal)
                {
                    return Failure("Избраното животно не е намерено или не е активно.");
                }

                var now = DateTimeOffset.UtcNow;

                var visit = new Visit(
                    animalId: dto.AnimalId,
                    doctorId: doctorId,
                    type: VisitType.Emergency,
                    chiefComplaint: dto.ChiefComplaint,
                    startedAtUtc: now,
                    appointmentId: null,
                    arrivalDelayMinutes: null);

                _dbContext.Visits.Add(visit);

                return Success(visit.Id);
            },
            cancellationToken);
    }

    public Task<VisitOperationResult> CompleteVisitAsync(
        Guid visitId,
        string? summaryNotes,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteLockedWriteAsync(
            async () =>
            {
                var roles = await GetActiveRolesAsync(
                    actingUserId,
                    cancellationToken);

                var visit = await _dbContext.Visits
                    .SingleOrDefaultAsync(
                        item => item.Id == visitId,
                        cancellationToken);

                if (visit is null)
                {
                    return Failure("Посещението не е намерено.");
                }

                var isAdmin = roles.Contains("ADMIN");
                var isAssignedDoctor = roles.Contains("DOCTOR")
                    && visit.DoctorId == actingUserId;

                if (!isAdmin && !isAssignedDoctor)
                {
                    return Failure(
                        "Нямаш право да завършиш това посещение.");
                }

                var now = DateTimeOffset.UtcNow;

                try
                {
                    visit.Complete(summaryNotes, now);
                }
                catch (Exception ex)
                    when (ex is InvalidOperationException
                          or ArgumentException)
                {
                    return Failure(ex.Message);
                }

                if (visit.AppointmentId.HasValue)
                {
                    var appointment = await _dbContext.Appointments
                        .SingleOrDefaultAsync(
                            item => item.Id == visit.AppointmentId.Value,
                            cancellationToken);

                    if (appointment is not null
                        && appointment.Status == AppointmentStatus.InProgress)
                    {
                        var before = new AppointmentSnapshot(appointment);
                        appointment.CompleteVisit(now);

                        var change = new AppointmentChange(
                            type: AppointmentChangeType.Completed,
                            before: before,
                            after: new AppointmentSnapshot(appointment),
                            changedByUserId: actingUserId,
                            changedAtUtc: now,
                            reason: "Посещението е завършено.");

                        _dbContext.AppointmentChanges.Add(change);
                    }
                }

                return Success(visit.Id);
            },
            cancellationToken);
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

    private async Task<bool> CanAccessVisitAsync(
        Visit visit,
        string actingUserId,
        HashSet<string> roles,
        CancellationToken cancellationToken)
    {
        if (roles.Contains("ADMIN"))
        {
            return true;
        }

        if (roles.Contains("DOCTOR") && visit.DoctorId == actingUserId)
        {
            return true;
        }

        if (roles.Contains("OWNER"))
        {
            return await _dbContext.AnimalOwnerships
                .AsNoTracking()
                .AnyAsync(
                    ownership =>
                        ownership.AnimalId == visit.AnimalId
                        && ownership.OwnerId == actingUserId
                        && ownership.IsActive,
                    cancellationToken);
        }

        return false;
    }

    private static bool CanManageAppointmentWorkflow(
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

    private async Task<VisitOperationResult> ExecuteLockedWriteAsync(
        Func<Task<VisitOperationResult>> operation,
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
                    THROW 51001, N'Visit lock unavailable.', 1;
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
                "Операцията е временно блокирана. Опитай отново.");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            _dbContext.ChangeTracker.Clear();

            return Failure(
                "За тази резервация вече е започнато посещение.");
        }
    }

    private VisitDto MapToDto(
        Visit visit,
        Dictionary<Guid, string> animalNames,
        Dictionary<string, string> doctorNames,
        string actingUserId,
        bool isAdmin,
        bool isDoctor)
    {
        var canComplete = visit.Status == VisitStatus.InProgress
            && (isAdmin || (isDoctor && visit.DoctorId == actingUserId));

        return new VisitDto
        {
            Id = visit.Id,
            AnimalId = visit.AnimalId,
            AnimalName = animalNames.GetValueOrDefault(
                visit.AnimalId,
                "(неизвестно животно)"),
            DoctorId = visit.DoctorId,
            DoctorUserName = doctorNames.GetValueOrDefault(
                visit.DoctorId,
                "(неизвестен лекар)"),
            AppointmentId = visit.AppointmentId,
            Type = visit.Type,
            Status = visit.Status,
            StartedAtLocal = _clinicTimeZone.ToLocal(visit.StartedAtUtc),
            CompletedAtLocal = visit.CompletedAtUtc.HasValue
                ? _clinicTimeZone.ToLocal(visit.CompletedAtUtc.Value)
                : null,
            ArrivalDelayMinutes = visit.ArrivalDelayMinutes,
            ChiefComplaint = visit.ChiefComplaint,
            SummaryNotes = visit.SummaryNotes,
            CanComplete = canComplete
        };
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

    private static VisitOperationResult Success(Guid? visitId)
    {
        return new VisitOperationResult
        {
            Succeeded = true,
            VisitId = visitId
        };
    }

    private static VisitOperationResult Failure(string error)
    {
        return new VisitOperationResult
        {
            Succeeded = false,
            Error = error
        };
    }
}