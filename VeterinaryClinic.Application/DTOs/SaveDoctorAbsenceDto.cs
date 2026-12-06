using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class SaveDoctorAbsenceDto : IValidatableObject
    {
        [Display(Name = "Начало на отсъствието")]
        [Required(ErrorMessage = "Въведи начална дата и час.")]
        [DataType(DataType.DateTime)]
        public DateTime? StartsAtLocal { get; set; }
        [Display(Name = "Край на отсъствието")]
        [Required(ErrorMessage = "Въведи крайна дата и час.")]
        [DataType(DataType.DateTime)]
        public DateTime? EndsAtLocal { get; set; }
        [Display(Name = "Причина")]
        [Required(ErrorMessage = "Въведи причина за отсъствието.")]
        [StringLength(
            1000,
            ErrorMessage = "Причината може да бъде до 1000 символа.")]
        public string Reason { get; set; } = string.Empty;
        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (StartsAtLocal.HasValue
                && EndsAtLocal.HasValue
                && StartsAtLocal.Value >= EndsAtLocal.Value)
            {
                yield return new ValidationResult(
                    "Началото на отсъствието трябва да е преди края.",
                    new[]
                    {
                    nameof(StartsAtLocal),
                    nameof(EndsAtLocal)
                    });
            }
        }
    }
}
