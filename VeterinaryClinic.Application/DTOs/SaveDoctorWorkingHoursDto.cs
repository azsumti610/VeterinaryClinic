using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class SaveDoctorWorkingHoursDto : IValidatableObject
    {
        [Display(Name = "Ден от седмицата")]
        [EnumDataType(
            typeof(DayOfWeek),
            ErrorMessage = "Избери валиден ден от седмицата.")]
        public DayOfWeek Day { get; set; } = DayOfWeek.Monday;
        [Display(Name = "Начален час")]
        [Required(ErrorMessage = "Въведи начален час.")]
        [DataType(DataType.Time)]
        public TimeOnly? StartTime { get; set; }
            = new TimeOnly(9, 0);
        [Display(Name = "Краен час")]
        [Required(ErrorMessage = "Въведи краен час.")]
        [DataType(DataType.Time)]
        public TimeOnly? EndTime { get; set; }
            = new TimeOnly(17, 0);
        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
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
}
