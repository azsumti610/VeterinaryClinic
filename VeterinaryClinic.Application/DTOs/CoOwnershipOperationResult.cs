using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class CoOwnershipOperationResult
    {
        public bool Succeeded { get; init; }
        public string? Error { get; init; }
        public Guid? RequestId { get; init; }
    }
}
