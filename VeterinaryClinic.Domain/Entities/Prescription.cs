using System;

namespace VeterinaryClinic.Domain.Entities;

public enum PrescriptionStatus
{
    Active = 1,
    Completed = 2,
    Cancelled = 3
}

public class Prescription
{
    public Guid Id { get; private set; }

    public Guid VisitId { get; private set; }

    public Guid AnimalId { get; private set; }

    public string DoctorId { get; private set; } = string.Empty;

    public string MedicationName { get; private set; } = string.Empty;

    public string Dosage { get; private set; } = string.Empty;

    public string Frequency { get; private set; } = string.Empty;

    public int DurationDays { get; private set; }

    public string? Instructions { get; private set; }

    public PrescriptionStatus Status { get; private set; }

    public bool IsPublished { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset LastModifiedAtUtc { get; private set; }

    private Prescription()
    {
    }

    public Prescription(
        Guid visitId,
        Guid animalId,
        string doctorId,
        string medicationName,
        string dosage,
        string frequency,
        int durationDays,
        string? instructions,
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

        if (string.IsNullOrWhiteSpace(medicationName) || medicationName.Trim().Length > 200)
        {
            throw new ArgumentException("Препаратът е задължителен (до 200 символа).");
        }

        if (string.IsNullOrWhiteSpace(dosage) || dosage.Trim().Length > 100)
        {
            throw new ArgumentException("Дозата е задължителна (до 100 символа).");
        }

        if (string.IsNullOrWhiteSpace(frequency) || frequency.Trim().Length > 150)
        {
            throw new ArgumentException("Честотата е задължителна (до 150 символа).");
        }

        if (durationDays <= 0 || durationDays > 365)
        {
            throw new ArgumentException("Продължителността трябва да е между 1 и 365 дни.");
        }

        var trimmedInstructions = string.IsNullOrWhiteSpace(instructions) ? null : instructions.Trim();
        if (trimmedInstructions is not null && trimmedInstructions.Length > 2000)
        {
            throw new ArgumentException("Инструкциите могат да са до 2000 символа.");
        }

        var utc = nowUtc.ToUniversalTime();
        Id = Guid.NewGuid();
        VisitId = visitId;
        AnimalId = animalId;
        DoctorId = doctorId;
        MedicationName = medicationName.Trim();
        Dosage = dosage.Trim();
        Frequency = frequency.Trim();
        DurationDays = durationDays;
        Instructions = trimmedInstructions;
        Status = PrescriptionStatus.Active;
        IsPublished = false;
        CreatedAtUtc = utc;
        LastModifiedAtUtc = utc;
    }

    public void SetStatus(PrescriptionStatus status, DateTimeOffset nowUtc)
    {
        Status = status;
        LastModifiedAtUtc = nowUtc.ToUniversalTime();
    }

    public void SetPublished(bool isPublished, DateTimeOffset nowUtc)
    {
        IsPublished = isPublished;
        LastModifiedAtUtc = nowUtc.ToUniversalTime();
    }
}