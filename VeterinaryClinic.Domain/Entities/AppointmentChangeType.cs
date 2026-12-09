using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Domain.Entities
{
    public enum AppointmentChangeType
    {
        Created = 0,
        Approved = 1,
        Rejected = 2,
        Cancelled = 3,
        Rescheduled = 4,
        Arrived = 5,
        VisitStarted = 6,
        Completed = 7,
        NoShow = 8
    }
}
