using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Domain.Entities
{
    public class ClinicWorkingHours
    {
        public Guid Id { get; private set; }
        public DayOfWeek Day { get; private set; }
        public TimeOnly StartTime { get; private set; }
        public TimeOnly EndTime { get; private set; }
        public bool IsActive { get; private set; }
        private ClinicWorkingHours()
        {
        }
        public ClinicWorkingHours(
            DayOfWeek day,
            TimeOnly startTime,
            TimeOnly endTime)
        {
            UpdateDetails(day, startTime, endTime);
            Id = Guid.NewGuid();
            IsActive = true;
        }
        public void UpdateDetails(
            DayOfWeek day,
            TimeOnly startTime,
            TimeOnly endTime)
        {
            if (!Enum.IsDefined(typeof(DayOfWeek), day))
            {
                throw new ArgumentException(
                    "Невалиден ден от седмицата.");
            }
            if (startTime >= endTime)
            {
                throw new ArgumentException(
                    "Началният час трябва да е преди крайния.");
            }
            Day = day;
            StartTime = startTime;
            EndTime = endTime;
        }
        public void SetActive(bool isActive)
        {
            IsActive = isActive;
        }
    }
}
