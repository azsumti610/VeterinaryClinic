using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class PrimaryOwnerChangeResult
    {
        public bool Succeeded { get; init; }
        public string? Error { get; init; }
        public Guid? ChangeId { get; init; }
    }
}
