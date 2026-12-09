using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Domain.Entities
{
    public enum AppointmentStatus
    {
        PendingApproval = 0,
        Confirmed = 1,
        Cancelled = 2,
        Rejected = 3,
        Arrived = 4,
        InProgress = 5,
        Completed = 6,
        NoShow = 7
    }
}
