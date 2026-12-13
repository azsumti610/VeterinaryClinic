using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Application.DTOs
{
    public sealed class NotificationDto
    {
        public Guid Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Message { get; init; } = string.Empty;
        public DateTime CreatedAtLocal { get; init; }
        public bool IsRead { get; init; }
        public DateTime? ReadAtLocal { get; init; }
        public Guid? RelatedAppointmentId { get; init; }
    }
}
