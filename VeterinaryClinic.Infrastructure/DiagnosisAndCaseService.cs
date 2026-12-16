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

public sealed class DiagnosisAndCaseService : IDiagnosisAndCaseService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ClinicTimeZone _clinicTimeZone;

    public DiagnosisAndCaseService(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        ClinicTimeZone clinicTimeZone)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _clinicTimeZone = clinicTimeZone;
    }

    public async Task<VisitDiagnosesAndCasesDto?> GetForVisitAsync(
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

        var cases = await _dbContext.MedicalCases
            .AsNoTracking()
            .Where(c => c.AnimalId == visit.AnimalId)
            .OrderBy(c => c.Status)
            .ThenByDescending(c => c.OpenedAtUtc)
            .ToListAsync(cancellationToken);

        var caseIds = cases.Select(c => c.Id).ToList();

        var caseVisits = caseIds.Count == 0
            ? new List<MedicalCaseVisit>()
            : await _dbContext.MedicalCaseVisits
                .AsNoTracking()
                .Where(cv => caseIds.Contains(cv.MedicalCaseId))
                .ToListAsync(cancellationToken);

        var diagnosesQuery = _dbContext.Diagnoses
            .AsNoTracking()
            .Where(d => d.VisitId == visitId);

        if (!isStaff)
        {
            diagnosesQuery = diagnosesQuery.Where(d => d.IsPublished);
        }

        var diagnoses = await diagnosesQuery
            .OrderByDescending(d => d.IsPrimary)
            .ThenBy(d => d.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var userIds = cases.Select(c => c.OpenedByDoctorId)
            .Concat(diagnoses.Select(d => d.DoctorId))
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

        var caseTitles = cases.ToDictionary(c => c.Id, c => c.Title);

        return new VisitDiagnosesAndCasesDto
        {
            VisitId = visit.Id,
            AnimalId = visit.AnimalId,
            AnimalName = animalName,
            Diagnoses = diagnoses.Select(d => new DiagnosisDto
            {
                Id = d.Id,
                VisitId = d.VisitId,
                MedicalCaseId = d.MedicalCaseId,
                MedicalCaseTitle = d.MedicalCaseId.HasValue
                    ? caseTitles.GetValueOrDefault(d.MedicalCaseId.Value)
                    : null,
                DoctorUserName = userNames.GetValueOrDefault(d.DoctorId, d.DoctorId),
                Name = d.Name,
                Type = d.Type,
                IsPrimary = d.IsPrimary,
                Notes = d.Notes,
                IsPublished = d.IsPublished,
                CreatedAtLocal = _clinicTimeZone.ToLocal(d.CreatedAtUtc)
            }).ToList(),
            AnimalCases = cases.Select(c => new MedicalCaseDto
            {
                Id = c.Id,
                AnimalId = c.AnimalId,
                Title = c.Title,
                Summary = c.Summary,
                Status = c.Status,
                OpenedByDoctorUserName = userNames.GetValueOrDefault(
                    c.OpenedByDoctorId,
                    c.OpenedByDoctorId),
                OpenedAtLocal = _clinicTimeZone.ToLocal(c.OpenedAtUtc),
                ClosedAtLocal = c.ClosedAtUtc.HasValue
                    ? _clinicTimeZone.ToLocal(c.ClosedAtUtc.Value)
                    : null,
                CloseNotes = c.CloseNotes,
                ReopenedAtLocal = c.ReopenedAtUtc.HasValue
                    ? _clinicTimeZone.ToLocal(c.ReopenedAtUtc.Value)
                    : null,
                ReopenReason = c.ReopenReason,
                LinkedVisitsCount = caseVisits.Count(cv => cv.MedicalCaseId == c.Id),
                IsCurrentVisitLinked = caseVisits.Any(
                    cv => cv.MedicalCaseId == c.Id && cv.VisitId == visitId)
            }).ToList()
        };
    }
    public async Task<MedicalOperationResult> AddDiagnosisAsync(
    Guid visitId,
    CreateDiagnosisDto dto,
    string actingUserId,
    CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalOperationResult.Fail("Само лекар може да добавя диагнози.");
        }

        var visit = await _dbContext.Visits
            .AsNoTracking()
            .SingleOrDefaultAsync(v => v.Id == visitId, cancellationToken);

        if (visit is null)
        {
            return MedicalOperationResult.Fail("Посещението не е намерено.");
        }

        var now = DateTimeOffset.UtcNow;

        if (dto.MedicalCaseId.HasValue)
        {
            var medicalCase = await _dbContext.MedicalCases
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    c => c.Id == dto.MedicalCaseId.Value && c.AnimalId == visit.AnimalId,
                    cancellationToken);

            if (medicalCase is null)
            {
                return MedicalOperationResult.Fail(
                    "Избраният медицински случай не принадлежи на това животно.");
            }

            var alreadyLinked = await _dbContext.MedicalCaseVisits
                .AnyAsync(
                    cv => cv.MedicalCaseId == medicalCase.Id && cv.VisitId == visitId,
                    cancellationToken);

            if (!alreadyLinked)
            {
                _dbContext.MedicalCaseVisits.Add(
                    new MedicalCaseVisit(medicalCase.Id, visitId, actingUserId, now));
            }
        }

        try
        {
            var diagnosis = new Diagnosis(
                visitId,
                visit.AnimalId,
                dto.MedicalCaseId,
                actingUserId,
                dto.Name,
                dto.Type,
                dto.IsPrimary,
                dto.Notes,
                now);

            _dbContext.Diagnoses.Add(diagnosis);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return MedicalOperationResult.Ok();
        }
        catch (ArgumentException ex)
        {
            return MedicalOperationResult.Fail(ex.Message);
        }
    }

    public async Task<MedicalOperationResult> UpdateDiagnosisTypeAsync(
        Guid diagnosisId,
        DiagnosisType newType,
        string? notes,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalOperationResult.Fail("Само лекар може да променя диагнози.");
        }

        var diagnosis = await _dbContext.Diagnoses
            .SingleOrDefaultAsync(d => d.Id == diagnosisId, cancellationToken);

        if (diagnosis is null)
        {
            return MedicalOperationResult.Fail("Диагнозата не е намерена.");
        }

        try
        {
            diagnosis.UpdateType(newType, notes, DateTimeOffset.UtcNow);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return MedicalOperationResult.Ok();
        }
        catch (ArgumentException ex)
        {
            return MedicalOperationResult.Fail(ex.Message);
        }
    }

    public async Task<MedicalOperationResult> SetDiagnosisPublishedAsync(
        Guid diagnosisId,
        bool publish,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalOperationResult.Fail("Само лекар може да публикува диагнози.");
        }

        var diagnosis = await _dbContext.Diagnoses
            .SingleOrDefaultAsync(d => d.Id == diagnosisId, cancellationToken);

        if (diagnosis is null)
        {
            return MedicalOperationResult.Fail("Диагнозата не е намерена.");
        }

        diagnosis.SetPublished(publish, DateTimeOffset.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MedicalOperationResult.Ok();
    }

    public async Task<MedicalOperationResult> CreateCaseAsync(
        Guid visitId,
        CreateMedicalCaseDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalOperationResult.Fail("Само лекар може да отваря медицински случаи.");
        }

        var visit = await _dbContext.Visits
            .AsNoTracking()
            .SingleOrDefaultAsync(v => v.Id == visitId, cancellationToken);

        if (visit is null)
        {
            return MedicalOperationResult.Fail("Посещението не е намерено.");
        }

        var now = DateTimeOffset.UtcNow;

        try
        {
            var medicalCase = new MedicalCase(
                visit.AnimalId,
                actingUserId,
                dto.Title,
                dto.Summary,
                now);

            _dbContext.MedicalCases.Add(medicalCase);
            _dbContext.MedicalCaseVisits.Add(
                new MedicalCaseVisit(medicalCase.Id, visitId, actingUserId, now));

            await _dbContext.SaveChangesAsync(cancellationToken);
            return MedicalOperationResult.Ok();
        }
        catch (ArgumentException ex)
        {
            return MedicalOperationResult.Fail(ex.Message);
        }
    }

    public async Task<MedicalOperationResult> LinkVisitToCaseAsync(
        Guid visitId,
        Guid medicalCaseId,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalOperationResult.Fail("Само лекар може да свързва посещения към случай.");
        }

        var visit = await _dbContext.Visits
            .AsNoTracking()
            .SingleOrDefaultAsync(v => v.Id == visitId, cancellationToken);

        if (visit is null)
        {
            return MedicalOperationResult.Fail("Посещението не е намерено.");
        }

        var medicalCase = await _dbContext.MedicalCases
            .AsNoTracking()
            .SingleOrDefaultAsync(
                c => c.Id == medicalCaseId && c.AnimalId == visit.AnimalId,
                cancellationToken);

        if (medicalCase is null)
        {
            return MedicalOperationResult.Fail("Случаят не е намерен за това животно.");
        }

        if (medicalCase.Status == MedicalCaseStatus.Closed)
        {
            return MedicalOperationResult.Fail(
                "Не може да се свързва посещение към приключен случай. Първо го отвори повторно.");
        }

        var exists = await _dbContext.MedicalCaseVisits
            .AnyAsync(
                cv => cv.MedicalCaseId == medicalCaseId && cv.VisitId == visitId,
                cancellationToken);

        if (exists)
        {
            return MedicalOperationResult.Ok();
        }

        _dbContext.MedicalCaseVisits.Add(
            new MedicalCaseVisit(medicalCaseId, visitId, actingUserId, DateTimeOffset.UtcNow));

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MedicalOperationResult.Ok();
    }

    public async Task<MedicalOperationResult> CloseCaseAsync(
        Guid medicalCaseId,
        string? closeNotes,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalOperationResult.Fail("Само лекар може да приключва медицински случаи.");
        }

        var medicalCase = await _dbContext.MedicalCases
            .SingleOrDefaultAsync(c => c.Id == medicalCaseId, cancellationToken);

        if (medicalCase is null)
        {
            return MedicalOperationResult.Fail("Случаят не е намерен.");
        }

        try
        {
            medicalCase.Close(actingUserId, closeNotes, DateTimeOffset.UtcNow);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return MedicalOperationResult.Ok();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return MedicalOperationResult.Fail(ex.Message);
        }
    }

    public async Task<MedicalOperationResult> ReopenCaseAsync(
        Guid medicalCaseId,
        string reason,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalOperationResult.Fail("Само лекар може да отваря повторно медицински случаи.");
        }

        var medicalCase = await _dbContext.MedicalCases
            .SingleOrDefaultAsync(c => c.Id == medicalCaseId, cancellationToken);

        if (medicalCase is null)
        {
            return MedicalOperationResult.Fail("Случаят не е намерен.");
        }

        try
        {
            medicalCase.Reopen(reason, DateTimeOffset.UtcNow);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return MedicalOperationResult.Ok();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return MedicalOperationResult.Fail(ex.Message);
        }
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