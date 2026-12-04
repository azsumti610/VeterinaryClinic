using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Domain.Entities
{
    public class DoctorAbsence
    {
        public Guid Id { get; private set; }
        public string DoctorId { get; private set; }
            = string.Empty;
        public DateTimeOffset StartsAtUtc { get; private set; }
        public DateTimeOffset EndsAtUtc { get; private set; }
        public string Reason { get; private set; }
            = string.Empty;
        public bool IsActive { get; private set; }
        private DoctorAbsence()
        {
        }
        public DoctorAbsence(
            string doctorId,
            DateTimeOffset startsAt,
            DateTimeOffset endsAt,
            string reason)
        {
            if (string.IsNullOrWhiteSpace(doctorId) ||
                doctorId.Length > 450)
            {
                throw new ArgumentException(
                    "Невалиден идентификатор на лекаря.");
            }
            UpdateDetails(startsAt, endsAt, reason);
            Id = Guid.NewGuid();
            DoctorId = doctorId;
            IsActive = true;
        }
        public void UpdateDetails(
            DateTimeOffset startsAt,
            DateTimeOffset endsAt,
            string reason)
        {
            if (startsAt == default || endsAt == default)
            {
                throw new ArgumentException(
                    "Началото и краят на отсъствието са задължителни.");
            }
            if (startsAt >= endsAt)
            {
                throw new ArgumentException(
                    "Началото на отсъствието трябва да е преди края.");
            }
            if (string.IsNullOrWhiteSpace(reason) ||
                reason.Length > 1000)
            {
                throw new ArgumentException(
                    "Причината е задължителна " +
                    "и може да е до 1000 символа.");
            }
            StartsAtUtc = startsAt.ToUniversalTime();
            EndsAtUtc = endsAt.ToUniversalTime();
            Reason = reason.Trim();
        }
        public void SetActive(bool isActive)
        {
            IsActive = isActive;
        }
    }
}
