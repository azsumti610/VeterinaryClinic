using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Infrastructure
{
    internal sealed class AvailabilityInterval
    {
        public DateTimeOffset StartUtc { get; }
        public DateTimeOffset EndUtc { get; }
        public AvailabilityInterval(
            DateTimeOffset start,
            DateTimeOffset end)
        {
            if (start >= end)
            {
                throw new ArgumentException(
                    "Началото на интервала трябва да е преди края.");
            }
            StartUtc = start.ToUniversalTime();
            EndUtc = end.ToUniversalTime();
        }
    }
}
