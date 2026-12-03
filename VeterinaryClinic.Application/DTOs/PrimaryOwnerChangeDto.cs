
using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class PrimaryOwnerChangeDto
    {
        public Guid Id { get; init; }
        public Guid AnimalId { get; init; }
        public string PreviousOwnerUserName { get; init; }
            = string.Empty;
        public string NewOwnerUserName { get; init; }
            = string.Empty;
        public string ChangedByUserName { get; init; }
            = string.Empty;
        public DateTime ChangedAtUtc { get; init; }
        public string Reason { get; init; } = string.Empty;
    }
}
