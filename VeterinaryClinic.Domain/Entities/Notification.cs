using System;

namespace VeterinaryClinic.Domain.Entities;

public sealed class Notification
{
    public Guid Id { get; private set; }

    public string UserId { get; private set; } = string.Empty;

    public string Title { get; private set; } = string.Empty;

    public string Message { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public bool IsRead { get; private set; }

    public DateTimeOffset? ReadAtUtc { get; private set; }

    public Guid? RelatedAppointmentId { get; private set; }

    private Notification()
    {
    }

    public Notification(
        string userId,
        string title,
        string message,
        DateTimeOffset createdAtUtc,
        Guid? relatedAppointmentId = null)
    {
        if (string.IsNullOrWhiteSpace(userId) || userId.Length > 450)
        {
            throw new ArgumentException("Невалиден получател на известието.");
        }

        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200)
        {
            throw new ArgumentException(
                "Заглавието е задължително и може да е до 200 символа.");
        }

        if (string.IsNullOrWhiteSpace(message) || message.Trim().Length > 1000)
        {
            throw new ArgumentException(
                "Съобщението е задължително и може да е до 1000 символа.");
        }

        if (createdAtUtc == default)
        {
            throw new ArgumentException("Липсва дата на създаване.");
        }

        Id = Guid.NewGuid();
        UserId = userId;
        Title = title.Trim();
        Message = message.Trim();
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
        IsRead = false;
        RelatedAppointmentId = relatedAppointmentId;
    }

    public void MarkAsRead(DateTimeOffset readAtUtc)
    {
        if (IsRead)
        {
            return;
        }

        if (readAtUtc == default)
        {
            throw new ArgumentException("Липсва час на прочитане.");
        }

        IsRead = true;
        ReadAtUtc = readAtUtc.ToUniversalTime();
    }
}