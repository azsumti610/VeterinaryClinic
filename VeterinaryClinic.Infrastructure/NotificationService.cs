using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;
using VeterinaryClinic.Infrastructure.Data;

namespace VeterinaryClinic.Infrastructure;

public sealed class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ClinicTimeZone _clinicTimeZone;

    public NotificationService(
        ApplicationDbContext dbContext,
        ClinicTimeZone clinicTimeZone)
    {
        _dbContext = dbContext;
        _clinicTimeZone = clinicTimeZone;
    }

    public async Task<IReadOnlyList<NotificationDto>> GetForUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<NotificationDto>();
        }

        var items = await _dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderBy(n => n.IsRead)
            .ThenByDescending(n => n.CreatedAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);

        return items
            .Select(n => new NotificationDto
            {
                Id = n.Id,
                Title = n.Title,
                Message = n.Message,
                CreatedAtLocal = _clinicTimeZone.ToLocal(n.CreatedAtUtc),
                IsRead = n.IsRead,
                ReadAtLocal = n.ReadAtUtc.HasValue
                    ? _clinicTimeZone.ToLocal(n.ReadAtUtc.Value)
                    : null,
                RelatedAppointmentId = n.RelatedAppointmentId
            })
            .ToList();
    }

    public async Task MarkAsReadAsync(
        Guid notificationId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        var notification = await _dbContext.Notifications
            .SingleOrDefaultAsync(
                n => n.Id == notificationId && n.UserId == userId,
                cancellationToken);

        if (notification is null || notification.IsRead)
        {
            return;
        }

        notification.MarkAsRead(DateTimeOffset.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAllAsReadAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        var unread = await _dbContext.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(cancellationToken);

        if (unread.Count == 0)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;

        foreach (var notification in unread)
        {
            notification.MarkAsRead(now);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}