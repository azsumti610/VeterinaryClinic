using System;

namespace VeterinaryClinic.Domain.Entities;

public sealed class Appointment
{
    public Guid Id { get; private set; }

    public Guid AnimalId { get; private set; }

    public string DoctorId { get; private set; } = string.Empty;

    public Guid ServiceId { get; private set; }

    public string BookedByUserId { get; private set; } = string.Empty;

    public string ServiceNameSnapshot { get; private set; }
        = string.Empty;

    public ClinicServiceType ServiceTypeSnapshot { get; private set; }

    public int DurationMinutesSnapshot { get; private set; }

    public int BufferMinutesSnapshot { get; private set; }

    public DateTimeOffset StartsAtUtc { get; private set; }

    public DateTimeOffset EndsAtUtc { get; private set; }

    public DateTimeOffset OccupiedUntilUtc { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset LastChangedAtUtc { get; private set; }

    public AppointmentStatus Status { get; private set; }

    public bool RequiresApproval
        => ServiceTypeSnapshot == ClinicServiceType.Surgery;

    private Appointment()
    {
    }

    public Appointment(
        Guid animalId,
        string doctorId,
        ClinicService service,
        DateTimeOffset startsAtUtc,
        string bookedByUserId,
        DateTimeOffset createdAtUtc)
    {
        if (animalId == Guid.Empty)
        {
            throw new ArgumentException(
                "Избери валидно животно.");
        }

        if (string.IsNullOrWhiteSpace(bookedByUserId)
            || bookedByUserId.Length > 450)
        {
            throw new ArgumentException(
                "Липсва валиден потребител, създал резервацията.");
        }

        ArgumentNullException.ThrowIfNull(service);

        if (!service.IsActive)
        {
            throw new ArgumentException(
                "Не може да резервираш неактивна услуга.");
        }

        if (createdAtUtc == default)
        {
            throw new ArgumentException(
                "Липсва дата на създаване.");
        }

        if (startsAtUtc <= createdAtUtc)
        {
            throw new ArgumentException(
                "Резервацията трябва да започва в бъдещето.");
        }

        Id = Guid.NewGuid();
        AnimalId = animalId;
        ServiceId = service.Id;
        BookedByUserId = bookedByUserId;

        ServiceNameSnapshot = service.Name;
        ServiceTypeSnapshot = service.Type;
        DurationMinutesSnapshot = service.DurationMinutes;
        BufferMinutesSnapshot = service.BufferMinutes;

        CreatedAtUtc = createdAtUtc.ToUniversalTime();
        LastChangedAtUtc = CreatedAtUtc;

        SetSchedule(doctorId, startsAtUtc);

        Status = RequiresApproval
            ? AppointmentStatus.PendingApproval
            : AppointmentStatus.Confirmed;
    }

    public void Approve(DateTimeOffset changedAtUtc)
    {
        var changeTime = ValidateChangeTime(changedAtUtc);

        if (Status != AppointmentStatus.PendingApproval)
        {
            throw new InvalidOperationException(
                "Само резервация, чакаща одобрение, може да бъде одобрена.");
        }

        if (StartsAtUtc <= changeTime)
        {
            throw new InvalidOperationException(
                "Не може да одобряваш резервация, чието начало вече е настъпило.");
        }

        Status = AppointmentStatus.Confirmed;
        LastChangedAtUtc = changeTime;
    }

    public void Reject(DateTimeOffset changedAtUtc)
    {
        var changeTime = ValidateChangeTime(changedAtUtc);

        if (Status != AppointmentStatus.PendingApproval)
        {
            throw new InvalidOperationException(
                "Само резервация, чакаща одобрение, може да бъде отказана.");
        }

        Status = AppointmentStatus.Rejected;
        LastChangedAtUtc = changeTime;
    }

    public void Cancel(DateTimeOffset changedAtUtc)
    {
        var changeTime = ValidateChangeTime(changedAtUtc);

        EnsureUpcomingAndMutable(changeTime);

        Status = AppointmentStatus.Cancelled;
        LastChangedAtUtc = changeTime;
    }

    public void Reschedule(
        string doctorId,
        DateTimeOffset startsAtUtc,
        DateTimeOffset changedAtUtc)
    {
        var changeTime = ValidateChangeTime(changedAtUtc);

        EnsureUpcomingAndMutable(changeTime);

        if (startsAtUtc <= changeTime)
        {
            throw new ArgumentException(
                "Новият начален час трябва да бъде в бъдещето.");
        }

        if (DoctorId == doctorId && StartsAtUtc == startsAtUtc)
        {
            throw new ArgumentException(
                "Избери различен начален час или друг лекар.");
        }

        SetSchedule(doctorId, startsAtUtc);

        Status = RequiresApproval
            ? AppointmentStatus.PendingApproval
            : AppointmentStatus.Confirmed;

        LastChangedAtUtc = changeTime;
    }
    public void MarkArrived(DateTimeOffset changedAtUtc)
    {
        var changeTime = ValidateChangeTime(changedAtUtc);

        if (Status != AppointmentStatus.Confirmed)
        {
            throw new InvalidOperationException(
                "Пристигане може да се отбележи само за потвърдена резервация.");
        }

        Status = AppointmentStatus.Arrived;
        LastChangedAtUtc = changeTime;
    }

    public void StartVisit(DateTimeOffset changedAtUtc)
    {
        var changeTime = ValidateChangeTime(changedAtUtc);

        if (Status != AppointmentStatus.Confirmed
            && Status != AppointmentStatus.Arrived)
        {
            throw new InvalidOperationException(
                "Посещение може да започне само от потвърдена или пристигнала резервация.");
        }

        Status = AppointmentStatus.InProgress;
        LastChangedAtUtc = changeTime;
    }

    public void CompleteVisit(DateTimeOffset changedAtUtc)
    {
        var changeTime = ValidateChangeTime(changedAtUtc);

        if (Status != AppointmentStatus.InProgress)
        {
            throw new InvalidOperationException(
                "Може да се завърши само започнато посещение.");
        }

        Status = AppointmentStatus.Completed;
        LastChangedAtUtc = changeTime;
    }

    public void MarkNoShow(DateTimeOffset changedAtUtc)
    {
        var changeTime = ValidateChangeTime(changedAtUtc);

        if (Status != AppointmentStatus.Confirmed)
        {
            throw new InvalidOperationException(
                "Неявяване може да се отбележи само за потвърдена резервация.");
        }

        Status = AppointmentStatus.NoShow;
        LastChangedAtUtc = changeTime;
    }

    private void SetSchedule(
        string doctorId,
        DateTimeOffset startsAtUtc)
    {
        if (string.IsNullOrWhiteSpace(doctorId)
            || doctorId.Length > 450)
        {
            throw new ArgumentException(
                "Невалиден идентификатор на лекаря.");
        }

        var normalizedStart = startsAtUtc.ToUniversalTime();

        var totalMinutes =
            DurationMinutesSnapshot + BufferMinutesSnapshot;

        if (normalizedStart
            > DateTimeOffset.MaxValue.AddMinutes(-totalMinutes))
        {
            throw new ArgumentException(
                "Началният час е извън поддържания диапазон.");
        }

        var end = normalizedStart.AddMinutes(
            DurationMinutesSnapshot);

        var occupiedUntil = normalizedStart.AddMinutes(
            totalMinutes);

        DoctorId = doctorId;
        StartsAtUtc = normalizedStart;
        EndsAtUtc = end;
        OccupiedUntilUtc = occupiedUntil;
    }

    private DateTimeOffset ValidateChangeTime(
        DateTimeOffset changedAtUtc)
    {
        if (changedAtUtc == default)
        {
            throw new ArgumentException(
                "Липсва дата на промяната.");
        }

        var normalizedTime = changedAtUtc.ToUniversalTime();

        if (normalizedTime < LastChangedAtUtc)
        {
            throw new ArgumentException(
                "Датата на промяната не може да е преди последната промяна.");
        }

        return normalizedTime;
    }

    private void EnsureUpcomingAndMutable(
        DateTimeOffset changeTime)
    {
        if (Status != AppointmentStatus.PendingApproval
            && Status != AppointmentStatus.Confirmed)
        {
            throw new InvalidOperationException(
                "Може да променяш само потвърдена резервация или такава, чакаща одобрение.");
        }

        if (StartsAtUtc <= changeTime)
        {
            throw new InvalidOperationException(
                "Отмяна и преместване са разрешени само преди началото на резервацията.");
        }
    }
}