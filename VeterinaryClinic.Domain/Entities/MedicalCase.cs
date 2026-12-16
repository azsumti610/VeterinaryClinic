using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Domain.Entities;

public enum MedicalCaseStatus
{
    Open = 1,
    Closed = 2
}

public class MedicalCase
{
    public Guid Id { get; private set; }

    public Guid AnimalId { get; private set; }

    public string OpenedByDoctorId { get; private set; } = string.Empty;

    public string Title { get; private set; } = string.Empty;

    public string? Summary { get; private set; }

    public MedicalCaseStatus Status { get; private set; }

    public DateTimeOffset OpenedAtUtc { get; private set; }

    public DateTimeOffset? ClosedAtUtc { get; private set; }

    public string? ClosedByUserId { get; private set; }

    public string? CloseNotes { get; private set; }

    public DateTimeOffset? ReopenedAtUtc { get; private set; }

    public string? ReopenReason { get; private set; }

    private MedicalCase()
    {
    }

    public MedicalCase(
        Guid animalId,
        string openedByDoctorId,
        string title,
        string? summary,
        DateTimeOffset nowUtc)
    {
        if (animalId == Guid.Empty)
        {
            throw new ArgumentException("Животното е задължително.");
        }

        if (string.IsNullOrWhiteSpace(openedByDoctorId) || openedByDoctorId.Length > 450)
        {
            throw new ArgumentException("Невалиден идентификатор на лекаря.");
        }

        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200)
        {
            throw new ArgumentException("Заглавието на случая е задължително (до 200 символа).");
        }

        Id = Guid.NewGuid();
        AnimalId = animalId;
        OpenedByDoctorId = openedByDoctorId;
        Title = title.Trim();
        Summary = NormalizeOptional(summary, 2000, "Описанието");
        Status = MedicalCaseStatus.Open;
        OpenedAtUtc = nowUtc.ToUniversalTime();
    }

    public void Close(string actingDoctorId, string? closeNotes, DateTimeOffset nowUtc)
    {
        if (Status == MedicalCaseStatus.Closed)
        {
            throw new InvalidOperationException("Случаят вече е приключен.");
        }

        Status = MedicalCaseStatus.Closed;
        ClosedAtUtc = nowUtc.ToUniversalTime();
        ClosedByUserId = actingDoctorId;
        CloseNotes = NormalizeOptional(closeNotes, 2000, "Бележките при приключване");
    }

    public void Reopen(string reason, DateTimeOffset nowUtc)
    {
        if (Status == MedicalCaseStatus.Open)
        {
            throw new InvalidOperationException("Случаят вече е отворен.");
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 1000)
        {
            throw new ArgumentException("Причината за повторно отваряне е задължителна (до 1000 символа).");
        }

        Status = MedicalCaseStatus.Open;
        ReopenedAtUtc = nowUtc.ToUniversalTime();
        ReopenReason = reason.Trim();
    }

    private static string? NormalizeOptional(string? value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{fieldName} може да е до {maxLength} символа.");
        }

        return trimmed;
    }
}

public class MedicalCaseVisit
{
    public Guid Id { get; private set; }

    public Guid MedicalCaseId { get; private set; }

    public Guid VisitId { get; private set; }

    public DateTimeOffset LinkedAtUtc { get; private set; }

    public string LinkedByUserId { get; private set; } = string.Empty;

    private MedicalCaseVisit()
    {
    }

    public MedicalCaseVisit(
        Guid medicalCaseId,
        Guid visitId,
        string linkedByUserId,
        DateTimeOffset nowUtc)
    {
        if (medicalCaseId == Guid.Empty || visitId == Guid.Empty)
        {
            throw new ArgumentException("Случаят и посещението са задължителни.");
        }

        if (string.IsNullOrWhiteSpace(linkedByUserId) || linkedByUserId.Length > 450)
        {
            throw new ArgumentException("Невалиден потребител.");
        }

        Id = Guid.NewGuid();
        MedicalCaseId = medicalCaseId;
        VisitId = visitId;
        LinkedByUserId = linkedByUserId;
        LinkedAtUtc = nowUtc.ToUniversalTime();
    }
}
