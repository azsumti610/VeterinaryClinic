using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Data;
using VeterinaryClinic.Infrastructure.Identity;

namespace VeterinaryClinic.Infrastructure;

public sealed class TreatmentService : ITreatmentService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ClinicTimeZone _clinicTimeZone;

    public TreatmentService(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        ClinicTimeZone clinicTimeZone)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _clinicTimeZone = clinicTimeZone;
    }

    public async Task<VisitTreatmentDto?> GetForVisitAsync(
        Guid visitId,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        var visit = await _dbContext.Visits
            .AsNoTracking()
            .SingleOrDefaultAsync(v => v.Id == visitId, cancellationToken);

        if (visit is null)
        {
            return null;
        }

        var (isStaff, isOwner) = await ResolveAccessAsync(
            visit.AnimalId,
            actingUserId,
            cancellationToken);

        if (!isStaff && !isOwner)
        {
            return null;
        }

        var animalName = await _dbContext.Animals
            .AsNoTracking()
            .Where(a => a.Id == visit.AnimalId)
            .Select(a => a.Name)
            .SingleOrDefaultAsync(cancellationToken) ?? "Неизвестно животно";

        var prescriptionsQuery = _dbContext.Prescriptions
            .AsNoTracking()
            .Where(p => p.VisitId == visitId);

        var administrationsQuery = _dbContext.TreatmentAdministrations
            .AsNoTracking()
            .Where(t => t.VisitId == visitId);

        if (!isStaff)
        {
            prescriptionsQuery = prescriptionsQuery.Where(p => p.IsPublished);
            administrationsQuery = administrationsQuery.Where(t => t.IsPublished);
        }

        var prescriptions = await prescriptionsQuery
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var administrations = await administrationsQuery
            .OrderByDescending(t => t.AdministeredAtUtc)
            .ToListAsync(cancellationToken);

        var userIds = prescriptions.Select(p => p.DoctorId)
            .Concat(administrations.Select(t => t.AdministeredByDoctorId))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var userNames = userIds.Count == 0
            ? new Dictionary<string, string>(StringComparer.Ordinal)
            : await _dbContext.Users
                .AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .ToDictionaryAsync(
                    u => u.Id,
                    u => u.UserName ?? u.Email ?? u.Id,
                    StringComparer.Ordinal,
                    cancellationToken);

        var prescriptionNames = prescriptions.ToDictionary(p => p.Id, p => p.MedicationName);

        return new VisitTreatmentDto
        {
            VisitId = visit.Id,
            AnimalId = visit.AnimalId,
            AnimalName = animalName,
            Prescriptions = prescriptions.Select(p => new PrescriptionDto
            {
                Id = p.Id,
                DoctorUserName = userNames.GetValueOrDefault(p.DoctorId, p.DoctorId),
                MedicationName = p.MedicationName,
                Dosage = p.Dosage,
                Frequency = p.Frequency,
                DurationDays = p.DurationDays,
                Instructions = p.Instructions,
                Status = p.Status,
                IsPublished = p.IsPublished,
                CreatedAtLocal = _clinicTimeZone.ToLocal(p.CreatedAtUtc)
            }).ToList(),
            Administrations = administrations.Select(t => new TreatmentAdministrationDto
            {
                Id = t.Id,
                PrescriptionId = t.PrescriptionId,
                PrescriptionMedicationName = t.PrescriptionId.HasValue
                    ? prescriptionNames.GetValueOrDefault(t.PrescriptionId.Value)
                    : null,
                AdministeredByUserName = userNames.GetValueOrDefault(
                    t.AdministeredByDoctorId,
                    t.AdministeredByDoctorId),
                MedicationName = t.MedicationName,
                Quantity = t.Quantity,
                Unit = t.Unit,
                BatchNumber = t.BatchNumber,
                AdministeredAtLocal = _clinicTimeZone.ToLocal(t.AdministeredAtUtc),
                Notes = t.Notes,
                IsPublished = t.IsPublished
            }).ToList()
        };
    }

    public async Task<MedicalOperationResult> AddPrescriptionAsync(
        Guid visitId,
        CreatePrescriptionDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalOperationResult.Fail("Само лекар може да създава предписания.");
        }

        var visit = await _dbContext.Visits
            .AsNoTracking()
            .SingleOrDefaultAsync(v => v.Id == visitId, cancellationToken);

        if (visit is null)
        {
            return MedicalOperationResult.Fail("Посещението не е намерено.");
        }

        try
        {
            var prescription = new Prescription(
                visitId,
                visit.AnimalId,
                actingUserId,
                dto.MedicationName,
                dto.Dosage,
                dto.Frequency,
                dto.DurationDays,
                dto.Instructions,
                DateTimeOffset.UtcNow);

            _dbContext.Prescriptions.Add(prescription);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return MedicalOperationResult.Ok();
        }
        catch (ArgumentException ex)
        {
            return MedicalOperationResult.Fail(ex.Message);
        }
    }

    public async Task<MedicalOperationResult> UpdatePrescriptionStatusAsync(
        Guid prescriptionId,
        PrescriptionStatus status,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalOperationResult.Fail("Само лекар може да променя предписания.");
        }

        var prescription = await _dbContext.Prescriptions
            .SingleOrDefaultAsync(p => p.Id == prescriptionId, cancellationToken);

        if (prescription is null)
        {
            return MedicalOperationResult.Fail("Предписанието не е намерено.");
        }

        prescription.SetStatus(status, DateTimeOffset.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MedicalOperationResult.Ok();
    }

    public async Task<MedicalOperationResult> SetPrescriptionPublishedAsync(
        Guid prescriptionId,
        bool publish,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalOperationResult.Fail("Само лекар може да публикува предписания.");
        }

        var prescription = await _dbContext.Prescriptions
            .SingleOrDefaultAsync(p => p.Id == prescriptionId, cancellationToken);

        if (prescription is null)
        {
            return MedicalOperationResult.Fail("Предписанието не е намерено.");
        }

        prescription.SetPublished(publish, DateTimeOffset.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MedicalOperationResult.Ok();
    }

    public async Task<MedicalOperationResult> RecordAdministrationAsync(
        Guid visitId,
        CreateTreatmentAdministrationDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalOperationResult.Fail("Само лекар може да отчита реални приложения.");
        }

        var visit = await _dbContext.Visits
            .AsNoTracking()
            .SingleOrDefaultAsync(v => v.Id == visitId, cancellationToken);

        if (visit is null)
        {
            return MedicalOperationResult.Fail("Посещението не е намерено.");
        }

        if (dto.PrescriptionId.HasValue)
        {
            var validPrescription = await _dbContext.Prescriptions
                .AsNoTracking()
                .AnyAsync(
                    p => p.Id == dto.PrescriptionId.Value && p.AnimalId == visit.AnimalId,
                    cancellationToken);

            if (!validPrescription)
            {
                return MedicalOperationResult.Fail("Избраното предписание не принадлежи на това животно.");
            }
        }

        try
        {
            var admin = new TreatmentAdministration(
                visitId,
                visit.AnimalId,
                dto.PrescriptionId,
                actingUserId,
                dto.MedicationName,
                dto.Quantity,
                dto.Unit,
                dto.BatchNumber,
                DateTimeOffset.UtcNow,
                dto.Notes);

            _dbContext.TreatmentAdministrations.Add(admin);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return MedicalOperationResult.Ok();
        }
        catch (ArgumentException ex)
        {
            return MedicalOperationResult.Fail(ex.Message);
        }
    }

    public async Task<MedicalOperationResult> SetAdministrationPublishedAsync(
        Guid administrationId,
        bool publish,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalOperationResult.Fail("Само лекар може да публикува приложения.");
        }

        var admin = await _dbContext.TreatmentAdministrations
            .SingleOrDefaultAsync(t => t.Id == administrationId, cancellationToken);

        if (admin is null)
        {
            return MedicalOperationResult.Fail("Записът за приложение не е намерен.");
        }

        admin.SetPublished(publish);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MedicalOperationResult.Ok();
    }

    private async Task<bool> IsDoctorAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        var user = await _userManager.FindByIdAsync(userId);
        return user is not null && await _userManager.IsInRoleAsync(user, "Doctor");
    }

    private async Task<(bool IsStaff, bool IsOwner)> ResolveAccessAsync(
        Guid animalId,
        string userId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return (false, false);
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return (false, false);
        }

        var isStaff = await _userManager.IsInRoleAsync(user, "Doctor")
            || await _userManager.IsInRoleAsync(user, "Admin");

        if (isStaff)
        {
            return (true, false);
        }

        var isOwner = await _dbContext.AnimalOwnerships
            .AsNoTracking()
            .AnyAsync(
                o => o.AnimalId == animalId && o.OwnerId == userId && o.IsActive,
                cancellationToken);

        return (false, isOwner);
    }
}