using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Domain.Entities
{
    public class ClinicService
    {
        public Guid Id { get; private set; }
        public string Name { get; private set; } = string.Empty;
        public ClinicServiceType Type { get; private set; }
        public int DurationMinutes { get; private set; }
        public int BufferMinutes { get; private set; }
        public bool IsActive { get; private set; }
        public bool RequiresApproval =>
            Type == ClinicServiceType.Surgery;
        private ClinicService()
        {
        }
        public ClinicService(
            string name,
            int durationMinutes,
            int bufferMinutes = 0,
            ClinicServiceType type = ClinicServiceType.General)
        {
            UpdateDetails(
                name,
                durationMinutes,
                bufferMinutes,
                type);
            Id = Guid.NewGuid();
            IsActive = true;
        }
        public void UpdateDetails(
            string name,
            int durationMinutes,
            int bufferMinutes,
            ClinicServiceType type)
        {
            if (string.IsNullOrWhiteSpace(name) ||
                name.Trim().Length > 100)
            {
                throw new ArgumentException(
                    "Името на услугата е задължително " +
                    "и може да е до 100 символа.");
            }
            if (!Enum.IsDefined(typeof(ClinicServiceType), type))
            {
                throw new ArgumentException(
                    "Невалиден тип на услугата.");
            }
            if (durationMinutes < 1 || durationMinutes > 1440)
            {
                throw new ArgumentException(
                    "Продължителността трябва да е " +
                    "между 1 и 1440 минути.");
            }
            if (bufferMinutes < 0 ||
                (long)durationMinutes + bufferMinutes > 1440)
            {
                throw new ArgumentException(
                    "Буферът не може да е отрицателен. " +
                    "Общото време с услугата не може да надвишава 24 часа.");
            }
            Name = name.Trim();
            Type = type;
            DurationMinutes = durationMinutes;
            BufferMinutes = bufferMinutes;
        }
        public void SetActive(bool isActive)
        {
            IsActive = isActive;
        }
    }
}
