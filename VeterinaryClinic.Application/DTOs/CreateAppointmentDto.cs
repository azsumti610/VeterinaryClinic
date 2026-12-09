using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class CreateAppointmentDto : IValidatableObject
    {
        [Display(Name = "Животно")]
        public Guid AnimalId { get; set; }
        [Display(Name = "Услуга")]
        public Guid ServiceId { get; set; }
        [Display(Name = "Лекар")]
        [Required(ErrorMessage = "Избери лекар.")]
        [StringLength(450)]
        public string DoctorId { get; set; } = string.Empty;
        [Display(Name = "Начална дата и час")]
        [Required(ErrorMessage = "Въведи начална дата и час.")]
        [DataType(DataType.DateTime)]
        public DateTime? StartsAtLocal { get; set; }
        [Display(Name = "Бележка (по желание)")]
        [StringLength(
            1000,
            ErrorMessage = "Бележката може да бъде до 1000 символа.")]
        public string? Notes { get; set; }
        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (AnimalId == Guid.Empty)
            {
                yield return new ValidationResult(
                    "Избери животно.",
                    new[] { nameof(AnimalId) });
            }
            if (ServiceId == Guid.Empty)
            {
                yield return new ValidationResult(
                    "Избери услуга.",
                    new[] { nameof(ServiceId) });
            }
        }
    }
}
