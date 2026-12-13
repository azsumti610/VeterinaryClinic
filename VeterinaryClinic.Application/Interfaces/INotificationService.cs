using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Application.Interfaces
{
    public interface INotificationService
    {
        Task<IReadOnlyList<NotificationDto>> GetForUserAsync(
            string userId,
            CancellationToken cancellationToken = default);
        Task MarkAsReadAsync(
            Guid notificationId,
            string userId,
            CancellationToken cancellationToken = default);
        Task MarkAllAsReadAsync(
            string userId,
            CancellationToken cancellationToken = default);
    }
}
