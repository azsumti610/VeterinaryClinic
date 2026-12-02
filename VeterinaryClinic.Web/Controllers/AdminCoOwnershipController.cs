using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.Interfaces;

namespace VeterinaryClinic.Web.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AdminCoOwnershipController : Controller
{
    private readonly ICoOwnershipService _coOwnership;

    public AdminCoOwnershipController(
        ICoOwnershipService coOwnership)
    {
        _coOwnership = coOwnership;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        CancellationToken cancellationToken)
    {
        var adminId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(adminId))
        {
            return Challenge();
        }

        var requests = await _coOwnership.GetPendingAsync(
            adminId,
            cancellationToken);

        return View(requests);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(
        [FromForm] Guid requestId,
        CancellationToken cancellationToken)
    {
        var adminId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(adminId))
        {
            return Challenge();
        }

        var result = await _coOwnership.ApproveAsync(
            requestId,
            adminId,
            cancellationToken);

        if (result.Succeeded)
        {
            TempData["Success"] =
                "Заявката е одобрена. Съсобственикът вече има достъп.";
        }
        else
        {
            TempData["Error"] =
                result.Error ?? "Заявката не беше одобрена.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(
        [FromForm] Guid requestId,
        [FromForm] string? reason,
        CancellationToken cancellationToken)
    {
        var adminId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(adminId))
        {
            return Challenge();
        }

        if (string.IsNullOrWhiteSpace(reason) ||
            reason.Length > 1000)
        {
            TempData["Error"] =
                "Въведи причина за отказ до 1000 символа.";

            return RedirectToAction(nameof(Index));
        }

        var result = await _coOwnership.RejectAsync(
            requestId,
            reason,
            adminId,
            cancellationToken);

        if (result.Succeeded)
        {
            TempData["Success"] =
                "Заявката е отказана. Не е предоставен достъп.";
        }
        else
        {
            TempData["Error"] =
                result.Error ?? "Заявката не беше отказана.";
        }

        return RedirectToAction(nameof(Index));
    }
}