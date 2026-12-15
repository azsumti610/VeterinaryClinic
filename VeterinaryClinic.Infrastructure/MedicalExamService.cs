using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Data;
using VeterinaryClinic.Infrastructure.Identity;

namespace VeterinaryClinic.Infrastructure;

public sealed class MedicalExamService : IMedicalExamService
{
    private const string ExamRecordType = "MedicalExam";

    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ClinicTimeZone _clinicTimeZone;

    public MedicalExamService(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        ClinicTimeZone clinicTimeZone)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _clinicTimeZone = clinicTimeZone;
    }

    public async Task<MedicalExamDto?> GetByVisitIdAsync(
        Guid visitId,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        var exam = await _dbContext.MedicalExams
            .AsNoTracking()
            .SingleOrDefaultAsync(e => e.VisitId == visitId, cancellationToken);

        if (exam is null)
        {
            return null;
        }

        var (isStaff, isOwner) = await ResolveAccessAsync(
            exam.AnimalId,
            actingUserId,
            cancellationToken);

        if (!isStaff && (!isOwner || !exam.IsPublished))
        {
            return null;
        }

        return await MapExamAsync(exam, includeRevisions: isStaff, cancellationToken);
    }

    public async Task<IReadOnlyList<MedicalExamDto>> GetByAnimalIdAsync(
        Guid animalId,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        var (isStaff, isOwner) = await ResolveAccessAsync(
            animalId,
            actingUserId,
            cancellationToken);

        if (!isStaff && !isOwner)
        {
            return Array.Empty<MedicalExamDto>();
        }

        var query = _dbContext.MedicalExams
            .AsNoTracking()
            .Where(e => e.AnimalId == animalId);

        if (!isStaff)
        {
            query = query.Where(e => e.IsPublished);
        }

        var exams = await query
            .OrderByDescending(e => e.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var result = new List<MedicalExamDto>(exams.Count);
        foreach (var exam in exams)
        {
            result.Add(await MapExamAsync(exam, includeRevisions: false, cancellationToken));
        }

        return result;
    }

    public async Task<MedicalExamOperationResult> SaveDraftAsync(
        Guid visitId,
        SaveMedicalExamDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalExamOperationResult.Fail(
                "Само лекар може да създава и редактира медицински прегледи.");
        }

        var visit = await _dbContext.Visits
            .AsNoTracking()
            .SingleOrDefaultAsync(v => v.Id == visitId, cancellationToken);

        if (visit is null)
        {
            return MedicalExamOperationResult.Fail("Посещението не е намерено.");
        }

        if (string.Equals(visit.Status.ToString(), "NoShow", StringComparison.OrdinalIgnoreCase))
        {
            return MedicalExamOperationResult.Fail(
                "Не може да се въвежда преглед за посещение със статус Неявяване.");
        }

        var now = DateTimeOffset.UtcNow;
        var existing = await _dbContext.MedicalExams
            .SingleOrDefaultAsync(e => e.VisitId == visitId, cancellationToken);

        try
        {
            if (existing is null)
            {
                var exam = new MedicalExam(
                    visit.Id,
                    visit.AnimalId,
                    actingUserId,
                    dto.ChiefComplaint,
                    dto.Anamnesis,
                    dto.ClinicalFindings,
                    dto.TemperatureC,
                    dto.WeightKg,
                    dto.HeartRateBpm,
                    dto.RespiratoryRateRpm,
                    dto.Conclusion,
                    dto.Recommendations,
                    now);

                _dbContext.MedicalExams.Add(exam);
                await _dbContext.SaveChangesAsync(cancellationToken);
                return MedicalExamOperationResult.Ok(exam.Id);
            }

            existing.UpdateDraft(
                dto.ChiefComplaint,
                dto.Anamnesis,
                dto.ClinicalFindings,
                dto.TemperatureC,
                dto.WeightKg,
                dto.HeartRateBpm,
                dto.RespiratoryRateRpm,
                dto.Conclusion,
                dto.Recommendations,
                actingUserId,
                now);

            await _dbContext.SaveChangesAsync(cancellationToken);
            return MedicalExamOperationResult.Ok(existing.Id);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return MedicalExamOperationResult.Fail(ex.Message);
        }
    }
    public async Task<MedicalExamOperationResult> FinalizeAsync(
    Guid visitId,
    string actingUserId,
    CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalExamOperationResult.Fail(
                "Само лекар може да финализира медицински преглед.");
        }

        var exam = await _dbContext.MedicalExams
            .SingleOrDefaultAsync(e => e.VisitId == visitId, cancellationToken);

        if (exam is null)
        {
            return MedicalExamOperationResult.Fail("Първо запази чернова на прегледа.");
        }

        try
        {
            exam.FinalizeExam(actingUserId, DateTimeOffset.UtcNow);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return MedicalExamOperationResult.Ok(exam.Id);
        }
        catch (InvalidOperationException ex)
        {
            return MedicalExamOperationResult.Fail(ex.Message);
        }
    }

    public async Task<MedicalExamOperationResult> AmendAsync(
        Guid visitId,
        AmendMedicalExamDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalExamOperationResult.Fail(
                "Само лекар може да коригира финализиран медицински преглед.");
        }

        if (string.IsNullOrWhiteSpace(dto.Reason))
        {
            return MedicalExamOperationResult.Fail("Причината за корекцията е задължителна.");
        }

        var exam = await _dbContext.MedicalExams
            .SingleOrDefaultAsync(e => e.VisitId == visitId, cancellationToken);

        if (exam is null)
        {
            return MedicalExamOperationResult.Fail("Прегледът не е намерен.");
        }

        var now = DateTimeOffset.UtcNow;

        var previousSnapshot = JsonSerializer.Serialize(new
        {
            exam.ChiefComplaint,
            exam.Anamnesis,
            exam.ClinicalFindings,
            exam.TemperatureC,
            exam.WeightKg,
            exam.HeartRateBpm,
            exam.RespiratoryRateRpm,
            exam.Conclusion,
            exam.Recommendations,
            exam.Status,
            exam.IsPublished
        });

        var lastRevision = await _dbContext.MedicalRecordRevisions
            .Where(r => r.RecordType == ExamRecordType && r.RecordId == exam.Id)
            .Select(r => (int?)r.RevisionNumber)
            .MaxAsync(cancellationToken) ?? 0;

        try
        {
            exam.ApplyAmendment(
                dto.Exam.ChiefComplaint,
                dto.Exam.Anamnesis,
                dto.Exam.ClinicalFindings,
                dto.Exam.TemperatureC,
                dto.Exam.WeightKg,
                dto.Exam.HeartRateBpm,
                dto.Exam.RespiratoryRateRpm,
                dto.Exam.Conclusion,
                dto.Exam.Recommendations,
                actingUserId,
                now);

            _dbContext.MedicalRecordRevisions.Add(new MedicalRecordRevision(
                ExamRecordType,
                exam.Id,
                lastRevision + 1,
                dto.Reason,
                actingUserId,
                now,
                previousSnapshot));

            await _dbContext.SaveChangesAsync(cancellationToken);
            return MedicalExamOperationResult.Ok(exam.Id);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return MedicalExamOperationResult.Fail(ex.Message);
        }
    }

    public async Task<MedicalExamOperationResult> SetPublishedAsync(
        Guid visitId,
        bool publish,
        string actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsDoctorAsync(actingUserId))
        {
            return MedicalExamOperationResult.Fail(
                "Само лекар може да публикува или оттегля медицински преглед.");
        }

        var exam = await _dbContext.MedicalExams
            .SingleOrDefaultAsync(e => e.VisitId == visitId, cancellationToken);

        if (exam is null)
        {
            return MedicalExamOperationResult.Fail("Прегледът не е намерен.");
        }

        try
        {
            var now = DateTimeOffset.UtcNow;
            if (publish)
            {
                exam.Publish(actingUserId, now);
            }
            else
            {
                exam.Unpublish(actingUserId, now);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            return MedicalExamOperationResult.Ok(exam.Id);
        }
        catch (InvalidOperationException ex)
        {
            return MedicalExamOperationResult.Fail(ex.Message);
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

    private async Task<MedicalExamDto> MapExamAsync(
        MedicalExam exam,
        bool includeRevisions,
        CancellationToken cancellationToken)
    {
        var animalName = await _dbContext.Animals
            .AsNoTracking()
            .Where(a => a.Id == exam.AnimalId)
            .Select(a => a.Name)
            .SingleOrDefaultAsync(cancellationToken) ?? "Неизвестно животно";

        var userIds = new HashSet<string>(StringComparer.Ordinal)
        {
            exam.DoctorId,
            exam.LastModifiedByUserId
        };

        List<MedicalRecordRevision> revisions = new();
        if (includeRevisions)
        {
            revisions = await _dbContext.MedicalRecordRevisions
                .AsNoTracking()
                .Where(r => r.RecordType == ExamRecordType && r.RecordId == exam.Id)
                .OrderByDescending(r => r.RevisionNumber)
                .ToListAsync(cancellationToken);

            foreach (var rev in revisions)
            {
                userIds.Add(rev.ModifiedByUserId);
            }
        }

        var userNames = await _dbContext.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(
                u => u.Id,
                u => u.UserName ?? u.Email ?? u.Id,
                StringComparer.Ordinal,
                cancellationToken);

        return new MedicalExamDto
        {
            Id = exam.Id,
            VisitId = exam.VisitId,
            AnimalId = exam.AnimalId,
            AnimalName = animalName,
            DoctorId = exam.DoctorId,
            DoctorUserName = userNames.GetValueOrDefault(exam.DoctorId, exam.DoctorId),
            ChiefComplaint = exam.ChiefComplaint,
            Anamnesis = exam.Anamnesis,
            ClinicalFindings = exam.ClinicalFindings,
            TemperatureC = exam.TemperatureC,
            WeightKg = exam.WeightKg,
            HeartRateBpm = exam.HeartRateBpm,
            RespiratoryRateRpm = exam.RespiratoryRateRpm,
            Conclusion = exam.Conclusion,
            Recommendations = exam.Recommendations,
            Status = exam.Status,
            IsPublished = exam.IsPublished,
            PublishedAtLocal = exam.PublishedAtUtc.HasValue
                ? _clinicTimeZone.ToLocal(exam.PublishedAtUtc.Value)
                : null,
            CreatedAtLocal = _clinicTimeZone.ToLocal(exam.CreatedAtUtc),
            FinalizedAtLocal = exam.FinalizedAtUtc.HasValue
                ? _clinicTimeZone.ToLocal(exam.FinalizedAtUtc.Value)
                : null,
            LastModifiedAtLocal = _clinicTimeZone.ToLocal(exam.LastModifiedAtUtc),
            LastModifiedByUserName = userNames.GetValueOrDefault(
                exam.LastModifiedByUserId,
                exam.LastModifiedByUserId),
            Revisions = revisions
                .Select(r => new MedicalRecordRevisionDto
                {
                    RevisionNumber = r.RevisionNumber,
                    Reason = r.Reason,
                    ModifiedByUserName = userNames.GetValueOrDefault(
                        r.ModifiedByUserId,
                        r.ModifiedByUserId),
                    ModifiedAtLocal = _clinicTimeZone.ToLocal(r.ModifiedAtUtc),
                    PreviousSnapshot = r.PreviousSnapshot
                })
                .ToList()
        };
    }
}