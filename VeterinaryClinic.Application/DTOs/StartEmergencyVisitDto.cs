using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.DTOs;

public sealed class StartEmergencyVisitDto : IValidatableObject
{
    [Display(Name = "Животно")]
    public Guid AnimalId { get; set; }

    [Display(Name = "Лекар")]
    [StringLength(450)]
    public string? DoctorId { get; set; }

    [Display(Name = "Причина за спешния прием")]
    [Required(ErrorMessage = "Въведи причина за спешния прием.")]
    [StringLength(
        1000,
        ErrorMessage = "Причината може да бъде до 1000 символа.")]
    public string ChiefComplaint { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (AnimalId == Guid.Empty)
        {
            yield return new ValidationResult(
                "Избери животно.",
                new[] { nameof(AnimalId) });
        }
    }
}