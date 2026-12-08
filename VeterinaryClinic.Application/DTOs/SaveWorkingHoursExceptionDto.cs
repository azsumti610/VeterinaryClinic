using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.DTOs;

public sealed class SaveWorkingHoursExceptionDto : IValidatableObject
{
    [Display(Name = "Дата")]
    [Required(ErrorMessage = "Избери дата.")]
    [DataType(DataType.Date)]
    public DateOnly? Date { get; set; }

    [Display(Name = "Затворено за целия ден")]
    public bool IsClosed { get; set; }

    [Display(Name = "Начален час")]
    [DataType(DataType.Time)]
    public TimeOnly? StartTime { get; set; }

    [Display(Name = "Краен час")]
    [DataType(DataType.Time)]
    public TimeOnly? EndTime { get; set; }

    [Display(Name = "Причина")]
    [Required(ErrorMessage = "Въведи причина за изключението.")]
    [StringLength(
        1000,
        ErrorMessage = "Причината може да бъде до 1000 символа.")]
    public string Reason { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (IsClosed)
        {
            yield break;
        }

        if (!StartTime.HasValue)
        {
            yield return new ValidationResult(
                "Въведи начален час, когато денят не е затворен.",
                new[] { nameof(StartTime) });
        }

        if (!EndTime.HasValue)
        {
            yield return new ValidationResult(
                "Въведи краен час, когато денят не е затворен.",
                new[] { nameof(EndTime) });
        }

        if (StartTime.HasValue
            && EndTime.HasValue
            && StartTime.Value >= EndTime.Value)
        {
            yield return new ValidationResult(
                "Началният час трябва да е преди крайния.",
                new[]
                {
                    nameof(StartTime),
                    nameof(EndTime)
                });
        }
    }
}