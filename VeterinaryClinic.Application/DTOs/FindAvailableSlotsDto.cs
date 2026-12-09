using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class FindAvailableSlotsDto : IValidatableObject
    {
        [Display(Name = "Услуга")]
        public Guid ServiceId { get; set; }
        [Display(Name = "Дата")]
        [Required(ErrorMessage = "Избери дата.")]
        [DataType(DataType.Date)]
        public DateOnly? Date { get; set; }
        [Display(Name = "Лекар")]
        [StringLength(
            450,
            ErrorMessage = "Невалиден идентификатор на лекаря.")]
        public string? DoctorId { get; set; }
        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (ServiceId == Guid.Empty)
            {
                yield return new ValidationResult(
                    "Избери услуга.",
                    new[] { nameof(ServiceId) });
            }
            if (Date.HasValue && Date.Value == DateOnly.MinValue)
            {
                yield return new ValidationResult(
                    "Избери валидна дата.",
                    new[] { nameof(Date) });
            }
        }
    }
}
