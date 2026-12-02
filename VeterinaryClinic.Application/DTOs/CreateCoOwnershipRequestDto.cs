using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class CreateCoOwnershipRequestDto
    {
        [Required(ErrorMessage = "Имейлът е задължителен.")]
        [EmailAddress(ErrorMessage = "Въведи валиден имейл.")]
        [StringLength(
        256,
        ErrorMessage = "Имейлът може да е до 256 символа.")]
        public string ProposedOwnerEmail { get; set; } = string.Empty;
    }
}
