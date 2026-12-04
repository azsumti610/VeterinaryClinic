using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VeterinaryClinic.Domain.Entities;

namespace VeterinaryClinic.Application.DTOs;

public sealed class SaveClinicServiceDto : IValidatableObject
{
    [Display(Name = "Наименование")]
    [Required(ErrorMessage = "Въведи наименование на услугата.")]
    [StringLength(
        100,
        ErrorMessage = "Наименованието може да бъде до 100 символа.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Вид услуга")]
    [EnumDataType(
        typeof(ClinicServiceType),
        ErrorMessage = "Избери валиден вид услуга.")]
    public ClinicServiceType Type { get; set; }
        = ClinicServiceType.General;

    [Display(Name = "Продължителност в минути")]
    [Range(
        1,
        1440,
        ErrorMessage = "Продължителността трябва да бъде между 1 и 1440 минути.")]
    public int DurationMinutes { get; set; } = 30;

    [Display(Name = "Буфер след услугата в минути")]
    [Range(
        0,
        1439,
        ErrorMessage = "Буферът трябва да бъде между 0 и 1439 минути.")]
    public int BufferMinutes { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if ((long)DurationMinutes + BufferMinutes > 1440)
        {
            yield return new ValidationResult(
                "Продължителността и буферът общо не могат да надвишават 1440 минути.",
                new[]
                {
                    nameof(DurationMinutes),
                    nameof(BufferMinutes)
                });
        }
    }
}