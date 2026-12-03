using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Domain.Entities;

public class PrimaryOwnerChange
{
    public Guid Id { get; private set; }

    public Guid AnimalId { get; private set; }

    public string PreviousOwnerId { get; private set; }
        = string.Empty;

    public string NewOwnerId { get; private set; }
        = string.Empty;

    public string ChangedByUserId { get; private set; }
        = string.Empty;

    public DateTime ChangedAtUtc { get; private set; }

    public string Reason { get; private set; }
        = string.Empty;

    private PrimaryOwnerChange()
    {
    }

    public PrimaryOwnerChange(
        Guid animalId,
        string previousOwnerId,
        string newOwnerId,
        string changedByUserId,
        string reason)
    {
        if (animalId == Guid.Empty)
        {
            throw new ArgumentException(
                "Липсва идентификатор на животното.");
        }

        if (string.IsNullOrWhiteSpace(previousOwnerId))
        {
            throw new ArgumentException(
                "Липсва предишният основен собственик.");
        }

        if (string.IsNullOrWhiteSpace(newOwnerId))
        {
            throw new ArgumentException(
                "Липсва новият основен собственик.");
        }

        if (previousOwnerId == newOwnerId)
        {
            throw new ArgumentException(
                "Новият основен собственик трябва да е различен.");
        }

        if (string.IsNullOrWhiteSpace(changedByUserId))
        {
            throw new ArgumentException(
                "Липсва администраторът, извършил промяната.");
        }

        if (string.IsNullOrWhiteSpace(reason) ||
            reason.Length > 1000)
        {
            throw new ArgumentException(
                "Причината е задължителна и може да е до 1000 символа.");
        }

        Id = Guid.NewGuid();
        AnimalId = animalId;
        PreviousOwnerId = previousOwnerId;
        NewOwnerId = newOwnerId;
        ChangedByUserId = changedByUserId;
        ChangedAtUtc = DateTime.UtcNow;
        Reason = reason.Trim();
    }
}
