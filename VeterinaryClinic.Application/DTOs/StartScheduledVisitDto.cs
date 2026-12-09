using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class StartScheduledVisitDto
    {
        [Display(Name = "Причина за посещението / оплакване")]
        [Required(ErrorMessage = "Въведи причина за посещението.")]
        [StringLength(
            1000,
            ErrorMessage = "Причината може да бъде до 1000 символа.")]
        public string ChiefComplaint { get; set; } = string.Empty;
        [Display(Name = "Закъснение в минути (по желание)")]
        [Range(
            0,
            720,
            ErrorMessage = "Закъснението трябва да бъде между 0 и 720 минути.")]
        public int? ArrivalDelayMinutes { get; set; }
    }
}
