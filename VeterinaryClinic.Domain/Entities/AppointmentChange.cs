using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Domain.Entities
{
    public sealed class AppointmentChange
    {
        public Guid Id { get; private set; }
        public Guid AppointmentId { get; private set; }
        public AppointmentChangeType Type { get; private set; }
        public string ChangedByUserId { get; private set; }
            = string.Empty;
        public DateTimeOffset ChangedAtUtc { get; private set; }
        public string Reason { get; private set; } = string.Empty;
        public AppointmentStatus? PreviousStatus { get; private set; }
        public AppointmentStatus NewStatus { get; private set; }
        public string? PreviousDoctorId { get; private set; }
        public string NewDoctorId { get; private set; }
            = string.Empty;
        public DateTimeOffset? PreviousStartsAtUtc { get; private set; }
        public DateTimeOffset? PreviousEndsAtUtc { get; private set; }
        public DateTimeOffset? PreviousOccupiedUntilUtc { get; private set; }
        public DateTimeOffset NewStartsAtUtc { get; private set; }
        public DateTimeOffset NewEndsAtUtc { get; private set; }
        public DateTimeOffset NewOccupiedUntilUtc { get; private set; }
        private AppointmentChange()
        {
        }
        public AppointmentChange(
            AppointmentChangeType type,
            AppointmentSnapshot? before,
            AppointmentSnapshot after,
            string changedByUserId,
            DateTimeOffset changedAtUtc,
            string reason)
        {
            ArgumentNullException.ThrowIfNull(after);
            if (!Enum.IsDefined(typeof(AppointmentChangeType), type))
            {
                throw new ArgumentException(
                    "Невалиден вид промяна.");
            }
            if (after.AppointmentId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Липсва валидна резервация.");
            }
            if (type == AppointmentChangeType.Created)
            {
                if (before is not null)
                {
                    throw new ArgumentException(
                        "При създаване не трябва да има предходно състояние.");
                }
            }
            else if (before is null)
            {
                throw new ArgumentException(
                    "За промяна на резервация е необходимо предходно състояние.");
            }
            if (before is not null
                && before.AppointmentId != after.AppointmentId)
            {
                throw new ArgumentException(
                    "Предишното и новото състояние трябва да са за една и съща резервация.");
            }
            if (string.IsNullOrWhiteSpace(changedByUserId)
                || changedByUserId.Length > 450)
            {
                throw new ArgumentException(
                    "Липсва валиден автор на промяната.");
            }
            if (changedAtUtc == default)
            {
                throw new ArgumentException(
                    "Липсва дата на промяната.");
            }
            if (string.IsNullOrWhiteSpace(reason)
                || reason.Length > 1000)
            {
                throw new ArgumentException(
                    "Причината е задължителна и може да е до 1000 символа.");
            }
            Id = Guid.NewGuid();
            AppointmentId = after.AppointmentId;
            Type = type;
            ChangedByUserId = changedByUserId;
            ChangedAtUtc = changedAtUtc.ToUniversalTime();
            Reason = reason.Trim();
            PreviousStatus = before?.Status;
            PreviousDoctorId = before?.DoctorId;
            PreviousStartsAtUtc = before?.StartsAtUtc;
            PreviousEndsAtUtc = before?.EndsAtUtc;
            PreviousOccupiedUntilUtc = before?.OccupiedUntilUtc;
            NewStatus = after.Status;
            NewDoctorId = after.DoctorId;
            NewStartsAtUtc = after.StartsAtUtc;
            NewEndsAtUtc = after.EndsAtUtc;
            NewOccupiedUntilUtc = after.OccupiedUntilUtc;
        }
    }
}
