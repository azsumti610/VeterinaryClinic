using System;
using System.Collections.Generic;
using System.Linq;
using VeterinaryClinic.Domain.Entities;

namespace VeterinaryClinic.Infrastructure;

internal static class WorkingHoursCoverage
{
    public static bool Covers(
        IEnumerable<ClinicWorkingHours> clinicHours,
        DayOfWeek day,
        TimeOnly startTime,
        TimeOnly endTime)
    {
        if (startTime >= endTime)
        {
            return false;
        }

        var coveredUntil = startTime;

        var intervals = clinicHours
            .Where(hours => hours.IsActive && hours.Day == day)
            .OrderBy(hours => hours.StartTime);

        foreach (var interval in intervals)
        {
            if (interval.EndTime <= coveredUntil)
            {
                continue;
            }

            if (interval.StartTime > coveredUntil)
            {
                return false;
            }

            coveredUntil = interval.EndTime;

            if (coveredUntil >= endTime)
            {
                return true;
            }
        }

        return false;
    }
}