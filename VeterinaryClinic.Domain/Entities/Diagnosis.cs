using System;

namespace VeterinaryClinic.Domain.Entities;

public enum DiagnosisType
{
    Suspected = 1,
    Confirmed = 2,
    RuledOut = 3
}

public class Diagnosis
{
    public Guid Id { get; private set; }

    public Guid VisitId { get; private set; }

    public Guid AnimalId { get; private set; }

    public Guid? MedicalCaseId { get; private set; }

    public string DoctorId { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public DiagnosisType Type { get; private set; }

    public bool IsPrimary { get; private set; }

    public string? Notes { get; private set; }

    public bool IsPublished { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset LastModifiedAtUtc { get; private set; }

    private Diagnosis()
    {
    }

    public Diagnosis(
        Guid visitId,
        Guid animalId,
        Guid? medicalCaseId,
        string doctorId,
        string name,
        DiagnosisType type,
        bool isPrimary,
        string? notes,
        DateTimeOffset nowUtc)
    {
        if (visitId == Guid.Empty || animalId == Guid.Empty)
        {
            throw new ArgumentException("Посещението и животното са задължителни.");
        }

        if (string.IsNullOrWhiteSpace(doctorId) || doctorId.Length > 450)
        {
            throw new ArgumentException("Невалиден идентификатор на лекаря.");
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 300)
        {
            throw new ArgumentException("Наименованието на диагнозата е задължително (до 300 символа).");
        }

        var trimmedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (trimmedNotes is not null && trimmedNotes.Length > 2000)
        {
            throw new ArgumentException("Бележките могат да са до 2000 символа.");
        }

        var utc = nowUtc.ToUniversalTime();
        Id = Guid.NewGuid();
        VisitId = visitId;
        AnimalId = animalId;
        MedicalCaseId = medicalCaseId;
        DoctorId = doctorId;
        Name = name.Trim();
        Type = type;
        IsPrimary = isPrimary;
        Notes = trimmedNotes;
        IsPublished = false;
        CreatedAtUtc = utc;
        LastModifiedAtUtc = utc;
    }

    public void UpdateType(DiagnosisType newType, string? notes, DateTimeOffset nowUtc)
    {
        var trimmedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (trimmedNotes is not null && trimmedNotes.Length > 2000)
        {
            throw new ArgumentException("Бележките могат да са до 2000 символа.");
        }

        Type = newType;
        Notes = trimmedNotes;
        LastModifiedAtUtc = nowUtc.ToUniversalTime();
    }

    public void SetPublished(bool isPublished, DateTimeOffset nowUtc)
    {
        IsPublished = isPublished;
        LastModifiedAtUtc = nowUtc.ToUniversalTime();
    }
}