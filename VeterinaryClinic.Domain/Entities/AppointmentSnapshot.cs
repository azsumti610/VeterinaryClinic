using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Domain.Entities
{
    public sealed class AppointmentSnapshot
    {
        public Guid AppointmentId { get; }
        public AppointmentStatus Status { get; }
        public string DoctorId { get; }
        public DateTimeOffset StartsAtUtc { get; }
        public DateTimeOffset EndsAtUtc { get; }
        public DateTimeOffset OccupiedUntilUtc { get; }
        public AppointmentSnapshot(Appointment appointment)
        {
            ArgumentNullException.ThrowIfNull(appointment);
            AppointmentId = appointment.Id;
            Status = appointment.Status;
            DoctorId = appointment.DoctorId;
            StartsAtUtc = appointment.StartsAtUtc;
            EndsAtUtc = appointment.EndsAtUtc;
            OccupiedUntilUtc = appointment.OccupiedUntilUtc;
        }
    }
}
