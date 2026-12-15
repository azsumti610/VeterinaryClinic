using System;

namespace VeterinaryClinic.Domain.Entities;

public class MedicalRecordRevision
{
    public Guid Id { get; private set; }

    public string RecordType { get; private set; } = string.Empty;

    public Guid RecordId { get; private set; }

    public int RevisionNumber { get; private set; }

    public string Reason { get; private set; } = string.Empty;

    public string ModifiedByUserId { get; private set; } = string.Empty;

    public DateTimeOffset ModifiedAtUtc { get; private set; }

    public string PreviousSnapshot { get; private set; } = string.Empty;

    private MedicalRecordRevision()
    {
    }

    public MedicalRecordRevision(
        string recordType,
        Guid recordId,
        int revisionNumber,
        string reason,
        string modifiedByUserId,
        DateTimeOffset modifiedAtUtc,
        string previousSnapshot)
    {
        if (string.IsNullOrWhiteSpace(recordType) || recordType.Trim().Length > 100)
        {
            throw new ArgumentException("Невалиден тип медицински запис.");
        }

        if (recordId == Guid.Empty)
        {
            throw new ArgumentException("Невалиден идентификатор на записа.");
        }

        if (revisionNumber <= 0)
        {
            throw new ArgumentException("Номерът на ревизията трябва да е положителен.");
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 1000)
        {
            throw new ArgumentException("Причината за корекцията е задължителна (до 1000 символа).");
        }

        if (string.IsNullOrWhiteSpace(modifiedByUserId) || modifiedByUserId.Length > 450)
        {
            throw new ArgumentException("Невалиден автор на корекцията.");
        }

        if (string.IsNullOrWhiteSpace(previousSnapshot))
        {
            throw new ArgumentException("Предходната версия е задължителна.");
        }

        Id = Guid.NewGuid();
        RecordType = recordType.Trim();
        RecordId = recordId;
        RevisionNumber = revisionNumber;
        Reason = reason.Trim();
        ModifiedByUserId = modifiedByUserId;
        ModifiedAtUtc = modifiedAtUtc.ToUniversalTime();
        PreviousSnapshot = previousSnapshot;
    }
}