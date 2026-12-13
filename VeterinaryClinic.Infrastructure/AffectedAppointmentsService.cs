using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Data;

namespace VeterinaryClinic.Infrastructure;

public sealed class AffectedAppointmentsService : IAffectedAppointmentsService
{
    private const int SearchHorizonDays = 7;
    private const int MaxAlternativesPerAppointment = 5;

    private readonly ApplicationDbContext _dbContext;
    private readonly ClinicTimeZone _clinicTimeZone;
    private readonly IAvailabilityService _availabilityService;
    private readonly IAppointmentService _appointmentService;

    public AffectedAppointmentsService(
        ApplicationDbContext dbContext,
        ClinicTimeZone clinicTimeZone,
        IAvailabilityService availabilityService,
        IAppointmentService appointmentService)
    {
        _dbContext = dbContext;
        _clinicTimeZone = clinicTimeZone;
        _availabilityService = availabilityService;
        _appointmentService = appointmentService;
    }

    public async Task<IReadOnlyList<AffectedAppointmentDto>> GetAffectedAsync(
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTimeOffset.UtcNow;

        var absences = await _dbContext.DoctorAbsences
            .AsNoTracking()
            .Where(a => a.IsActive && a.EndsAtUtc > nowUtc)
            .OrderBy(a => a.StartsAtUtc)
            .ToListAsync(cancellationToken);

        if (absences.Count == 0)
        {
            return Array.Empty<AffectedAppointmentDto>();
        }

        var doctorIds = absences
            .Select(a => a.DoctorId)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var activeAppointments = await _dbContext.Appointments
            .AsNoTracking()
            .Where(a =>
                doctorIds.Contains(a.DoctorId) &&
                a.EndsAtUtc > nowUtc &&
                (a.Status == AppointmentStatus.PendingApproval ||
                 a.Status == AppointmentStatus.Confirmed))
            .OrderBy(a => a.StartsAtUtc)
            .ToListAsync(cancellationToken);

        var affectedPairs = new List<(Domain.Entities.Appointment Appointment, Domain.Entities.DoctorAbsence Absence)>();

        foreach (var appointment in activeAppointments)
        {
            var matchingAbsence = absences.FirstOrDefault(abs =>
                string.Equals(abs.DoctorId, appointment.DoctorId, StringComparison.Ordinal) &&
                appointment.StartsAtUtc < abs.EndsAtUtc &&
                abs.StartsAtUtc < appointment.EndsAtUtc);

            if (matchingAbsence is not null)
            {
                affectedPairs.Add((appointment, matchingAbsence));
            }
        }

        if (affectedPairs.Count == 0)
        {
            return Array.Empty<AffectedAppointmentDto>();
        }

        var animalIds = affectedPairs
            .Select(p => p.Appointment.AnimalId)
            .Distinct()
            .ToList();

        var animalNames = await _dbContext.Animals
            .AsNoTracking()
            .Where(a => animalIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => a.Name, cancellationToken);

        var doctorNames = await _dbContext.Users
            .AsNoTracking()
            .Where(u => doctorIds.Contains(u.Id))
            .ToDictionaryAsync(
                u => u.Id,
                u => u.UserName ?? u.Email ?? u.Id,
                StringComparer.Ordinal,
                cancellationToken);

        var todayLocal = DateOnly.FromDateTime(_clinicTimeZone.ToLocal(nowUtc));
        var results = new List<AffectedAppointmentDto>(affectedPairs.Count);

        foreach (var (appointment, absence) in affectedPairs)
        {
            var startsAtLocal = _clinicTimeZone.ToLocal(appointment.StartsAtUtc);
            var endsAtLocal = _clinicTimeZone.ToLocal(appointment.EndsAtUtc);

            var alternatives = await FindAlternativesAsync(
                appointment.ServiceId,
                appointment.StartsAtUtc,
                appointment.DoctorId,
                todayLocal,
                actingUserId,
                cancellationToken);

            results.Add(new AffectedAppointmentDto
            {
                AppointmentId = appointment.Id,
                AnimalId = appointment.AnimalId,
                AnimalName = animalNames.TryGetValue(appointment.AnimalId, out var animalName)
                    ? animalName
                    : "Неизвестно животно",
                ServiceName = appointment.ServiceNameSnapshot,
                Status = appointment.Status,
                DoctorId = appointment.DoctorId,
                DoctorUserName = doctorNames.TryGetValue(appointment.DoctorId, out var doctorName)
                    ? doctorName
                    : appointment.DoctorId,
                StartsAtLocal = startsAtLocal,
                EndsAtLocal = endsAtLocal,
                AbsenceReason = absence.Reason,
                AbsenceStartsAtLocal = _clinicTimeZone.ToLocal(absence.StartsAtUtc),
                AbsenceEndsAtLocal = _clinicTimeZone.ToLocal(absence.EndsAtUtc),
                Alternatives = alternatives
            });
        }

        return results;
    }

    public Task<AppointmentOperationResult> ApplyAlternativeAsync(
        Guid appointmentId,
        string newDoctorId,
        DateTime newStartsAtLocal,
        string reason,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        var effectiveReason = string.IsNullOrWhiteSpace(reason)
            ? "Преместване поради отсъствие на лекар."
            : reason.Trim();

        return _appointmentService.RescheduleAsync(
            appointmentId,
            new RescheduleAppointmentDto
            {
                DoctorId = newDoctorId,
                StartsAtLocal = newStartsAtLocal,
                Reason = effectiveReason
            },
            actingUserId,
            cancellationToken);
    }

    private async Task<IReadOnlyList<AppointmentAlternativeDto>> FindAlternativesAsync(
        Guid serviceId,
        DateTimeOffset originalStartsAtUtc,
        string originalDoctorId,
        DateOnly todayLocal,
        string actingUserId,
        CancellationToken cancellationToken)
    {
        var originalDateLocal = DateOnly.FromDateTime(
            _clinicTimeZone.ToLocal(originalStartsAtUtc));

        var startDate = originalDateLocal < todayLocal
            ? todayLocal
            : originalDateLocal;

        var candidates = new List<AvailableSlotDto>();

        for (var offset = 0; offset < SearchHorizonDays; offset++)
        {
            var date = startDate.AddDays(offset);

            var searchResult = await _availabilityService.FindAsync(
                new FindAvailableSlotsDto
                {
                    ServiceId = serviceId,
                    Date = date,
                    DoctorId = null
                },
                actingUserId,
                cancellationToken);

            if (!searchResult.Succeeded || searchResult.Slots.Count == 0)
            {
                continue;
            }

            candidates.AddRange(searchResult.Slots);

            if (candidates.Count >= MaxAlternativesPerAppointment * 3)
            {
                break;
            }
        }

        return candidates
            .OrderByDescending(slot =>
                slot.StartsAtUtc == originalStartsAtUtc &&
                !string.Equals(slot.DoctorId, originalDoctorId, StringComparison.Ordinal))
            .ThenByDescending(slot =>
                DateOnly.FromDateTime(slot.StartsAtLocal) == originalDateLocal)
            .ThenBy(slot =>
                Math.Abs((slot.StartsAtUtc - originalStartsAtUtc).TotalMinutes))
            .ThenBy(slot => slot.DoctorUserName, StringComparer.OrdinalIgnoreCase)
            .Take(MaxAlternativesPerAppointment)
            .Select(slot => new AppointmentAlternativeDto
            {
                DoctorId = slot.DoctorId,
                DoctorUserName = slot.DoctorUserName,
                StartsAtLocal = slot.StartsAtLocal,
                EndsAtLocal = slot.EndsAtLocal,
                IsSameTimeSlot = slot.StartsAtUtc == originalStartsAtUtc
            })
            .ToList();
    }
}