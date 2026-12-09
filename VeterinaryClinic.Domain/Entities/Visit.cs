using System;

namespace VeterinaryClinic.Domain.Entities;

public sealed class Visit
{
    public Guid Id { get; private set; }

    public Guid AnimalId { get; private set; }

    public string DoctorId { get; private set; } = string.Empty;

    public Guid? AppointmentId { get; private set; }

    public VisitType Type { get; private set; }

    public VisitStatus Status { get; private set; }

    public DateTimeOffset StartedAtUtc { get; private set; }

    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public int? ArrivalDelayMinutes { get; private set; }

    public string ChiefComplaint { get; private set; } = string.Empty;

    public string? SummaryNotes { get; private set; }

    private Visit()
    {
    }

    public Visit(
        Guid animalId,
        string doctorId,
        VisitType type,
        string chiefComplaint,
        DateTimeOffset startedAtUtc,
        Guid? appointmentId = null,
        int? arrivalDelayMinutes = null)
    {
        if (animalId == Guid.Empty)
        {
            throw new ArgumentException("Избери валидно животно.");
        }

        if (string.IsNullOrWhiteSpace(doctorId) || doctorId.Length > 450)
        {
            throw new ArgumentException("Невалиден идентификатор на лекаря.");
        }

        if (!Enum.IsDefined(typeof(VisitType), type))
        {
            throw new ArgumentException("Невалиден вид посещение.");
        }

        if (type == VisitType.Scheduled
            && (!appointmentId.HasValue || appointmentId.Value == Guid.Empty))
        {
            throw new ArgumentException(
                "Планираното посещение трябва да е свързано с резервация.");
        }

        if (type == VisitType.Emergency && appointmentId.HasValue)
        {
            throw new ArgumentException(
                "Спешният прием не се обвързва с предварителна резервация.");
        }

        if (string.IsNullOrWhiteSpace(chiefComplaint)
            || chiefComplaint.Trim().Length > 1000)
        {
            throw new ArgumentException(
                "Причината за посещението е задължителна и може да е до 1000 символа.");
        }

        if (startedAtUtc == default)
        {
            throw new ArgumentException("Липсва начален час на посещението.");
        }

        if (arrivalDelayMinutes.HasValue && arrivalDelayMinutes.Value < 0)
        {
            throw new ArgumentException(
                "Закъснението не може да бъде отрицателно число.");
        }

        Id = Guid.NewGuid();
        AnimalId = animalId;
        DoctorId = doctorId;
        AppointmentId = appointmentId;
        Type = type;
        Status = VisitStatus.InProgress;
        StartedAtUtc = startedAtUtc.ToUniversalTime();
        ArrivalDelayMinutes = arrivalDelayMinutes;
        ChiefComplaint = chiefComplaint.Trim();
    }

    public void Complete(string? summaryNotes, DateTimeOffset completedAtUtc)
    {
        if (Status != VisitStatus.InProgress)
        {
            throw new InvalidOperationException(
                "Само текущо посещение може да бъде завършено.");
        }

        if (completedAtUtc == default)
        {
            throw new ArgumentException("Липсва час на завършване.");
        }

        var normalizedCompleted = completedAtUtc.ToUniversalTime();

        if (normalizedCompleted < StartedAtUtc)
        {
            throw new ArgumentException(
                "Часът на завършване не може да е преди началото на посещението.");
        }

        if (summaryNotes is not null && summaryNotes.Trim().Length > 2000)
        {
            throw new ArgumentException(
                "Бележките могат да бъдат до 2000 символа.");
        }

        Status = VisitStatus.Completed;
        CompletedAtUtc = normalizedCompleted;
        SummaryNotes = string.IsNullOrWhiteSpace(summaryNotes)
            ? null
            : summaryNotes.Trim();
    }
}