using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.Interfaces;

namespace VeterinaryClinic.Web.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(
    Duration = 0,
    Location = ResponseCacheLocation.None,
    NoStore = true)]
public sealed class AdminAffectedAppointmentsController : Controller
{
    private readonly IAffectedAppointmentsService _affectedAppointmentsService;

    public AdminAffectedAppointmentsController(
        IAffectedAppointmentsService affectedAppointmentsService)
    {
        _affectedAppointmentsService = affectedAppointmentsService;
    }

    private string CurrentUserId
        => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? string.Empty;

    [HttpGet]
    public async Task<IActionResult> Index(
        CancellationToken cancellationToken)
    {
        var items = await _affectedAppointmentsService.GetAffectedAsync(
            CurrentUserId,
            cancellationToken);

        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyAlternative(
        Guid appointmentId,
        string newDoctorId,
        DateTime newStartsAtLocal,
        string reason,
        CancellationToken cancellationToken)
    {
        var result = await _affectedAppointmentsService.ApplyAlternativeAsync(
            appointmentId,
            newDoctorId,
            newStartsAtLocal,
            reason,
            CurrentUserId,
            cancellationToken);

        if (result.Succeeded)
        {
            TempData["SuccessMessage"] =
                "Резервацията беше преместена успешно и засегнатите са уведомени.";
        }
        else
        {
            TempData["ErrorMessage"] =
                result.Error ?? "Резервацията не можа да бъде преместена.";
        }

        return RedirectToAction(nameof(Index));
    }
}