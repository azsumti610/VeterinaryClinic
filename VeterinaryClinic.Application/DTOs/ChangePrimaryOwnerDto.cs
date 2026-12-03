using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.DTOs;

public sealed class ChangePrimaryOwnerDto
{
    [Required(ErrorMessage = "Избери нов основен собственик.")]
    [StringLength(450)]
    public string NewOwnerId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Причината е задължителна.")]
    [StringLength(
        1000,
        ErrorMessage = "Причината може да е до 1000 символа.")]
    public string Reason { get; set; } = string.Empty;
}