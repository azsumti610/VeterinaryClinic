using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class AvailableSlotsResult
    {
        public bool Succeeded { get; init; }
        public string? Error { get; init; }
        public IReadOnlyList<AvailableSlotDto> Slots { get; init; }
            = Array.Empty<AvailableSlotDto>();
    }
}
