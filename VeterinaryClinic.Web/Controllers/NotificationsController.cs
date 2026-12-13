using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.Interfaces;

namespace VeterinaryClinic.Web.Controllers;

[Authorize(Roles = "Admin,Doctor,Owner")]
[ResponseCache(
    Duration = 0,
    Location = ResponseCacheLocation.None,
    NoStore = true)]
public sealed class NotificationsController : Controller
{
    private readonly INotificationService _notificationService;

    public NotificationsController(
        INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    private string CurrentUserId
        => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? string.Empty;

    [HttpGet]
    public async Task<IActionResult> Index(
        CancellationToken cancellationToken)
    {
        var notifications = await _notificationService.GetForUserAsync(
            CurrentUserId,
            cancellationToken);

        return View(notifications);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _notificationService.MarkAsReadAsync(
            id,
            CurrentUserId,
            cancellationToken);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead(
        CancellationToken cancellationToken)
    {
        await _notificationService.MarkAllAsReadAsync(
            CurrentUserId,
            cancellationToken);

        return RedirectToAction(nameof(Index));
    }
}