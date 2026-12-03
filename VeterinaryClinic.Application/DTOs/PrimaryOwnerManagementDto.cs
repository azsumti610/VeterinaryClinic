using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class PrimaryOwnerManagementDto
    {
        public Guid AnimalId { get; init; }
        public string AnimalName { get; init; } = string.Empty;
        public string Species { get; init; } = string.Empty;
        public string? CurrentPrimaryOwnerId { get; init; }
        public string? CurrentPrimaryOwnerUserName { get; init; }
        public IReadOnlyList<PrimaryOwnerCandidateDto> Candidates
        { get; init; }
            = Array.Empty<PrimaryOwnerCandidateDto>();
        public IReadOnlyList<PrimaryOwnerChangeDto> History
        { get; init; }
            = Array.Empty<PrimaryOwnerChangeDto>();
    }
}
