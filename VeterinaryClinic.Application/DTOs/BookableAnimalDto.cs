using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class BookableAnimalDto
    {
        public Guid AnimalId { get; init; }
        public string Name { get; init; } = string.Empty;
        public string Species { get; init; } = string.Empty;
    }
}
