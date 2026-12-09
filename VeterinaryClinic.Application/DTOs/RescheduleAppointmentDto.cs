using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class RescheduleAppointmentDto
    {
        [Display(Name = "Нов лекар")]
        [Required(ErrorMessage = "Избери лекар.")]
        [StringLength(450)]
        public string DoctorId { get; set; } = string.Empty;
        [Display(Name = "Нова начална дата и час")]
        [Required(ErrorMessage = "Въведи нова дата и час.")]
        [DataType(DataType.DateTime)]
        public DateTime? StartsAtLocal { get; set; }
        [Display(Name = "Причина за преместването")]
        [Required(ErrorMessage = "Въведи причина за преместването.")]
        [StringLength(
            1000,
            ErrorMessage = "Причината може да бъде до 1000 символа.")]
        public string Reason { get; set; } = string.Empty;
    }
}
