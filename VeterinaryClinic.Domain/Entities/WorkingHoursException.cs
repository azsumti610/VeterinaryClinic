using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Domain.Entities
{
    public class WorkingHoursException
    {
        public Guid Id { get; private set; }
        public string? DoctorId { get; private set; }
        public DateOnly Date { get; private set; }
        public bool IsClosed { get; private set; }
        public TimeOnly? StartTime { get; private set; }
        public TimeOnly? EndTime { get; private set; }
        public string Reason { get; private set; }
            = string.Empty;
        public bool IsActive { get; private set; }
        private WorkingHoursException()
        {
        }
        public WorkingHoursException(
            DateOnly date,
            bool isClosed,
            string reason,
            TimeOnly? startTime = null,
            TimeOnly? endTime = null,
            string? doctorId = null)
        {
            if (doctorId is not null &&
                (string.IsNullOrWhiteSpace(doctorId) ||
                 doctorId.Length > 450))
            {
                throw new ArgumentException(
                    "Невалиден идентификатор на лекаря.");
            }
            UpdateDetails(
                date,
                isClosed,
                reason,
                startTime,
                endTime);
            Id = Guid.NewGuid();
            DoctorId = doctorId;
            IsActive = true;
        }
        public void UpdateDetails(
            DateOnly date,
            bool isClosed,
            string reason,
            TimeOnly? startTime,
            TimeOnly? endTime)
        {
            if (date == default)
            {
                throw new ArgumentException(
                    "Датата на изключението е задължителна.");
            }
            if (string.IsNullOrWhiteSpace(reason) ||
                reason.Length > 1000)
            {
                throw new ArgumentException(
                    "Причината е задължителна " +
                    "и може да е до 1000 символа.");
            }
            if (isClosed)
            {
                if (startTime.HasValue || endTime.HasValue)
                {
                    throw new ArgumentException(
                        "За неработен ден не трябва да се задават часове.");
                }
            }
            else
            {
                if (!startTime.HasValue ||
                    !endTime.HasValue ||
                    startTime.Value >= endTime.Value)
                {
                    throw new ArgumentException(
                        "Задай валиден работен интервал: " +
                        "началният час трябва да е преди крайния.");
                }
            }
            Date = date;
            IsClosed = isClosed;
            StartTime = startTime;
            EndTime = endTime;
            Reason = reason.Trim();
        }
        public void SetActive(bool isActive)
        {
            IsActive = isActive;
        }
    }
}
