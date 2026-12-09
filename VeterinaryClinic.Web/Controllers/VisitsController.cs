using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;
using VeterinaryClinic.Web.ViewModels;

namespace VeterinaryClinic.Web.Controllers;

[Authorize(Roles = "Admin,Doctor,Owner")]
[ResponseCache(
    Duration = 0,
    Location = ResponseCacheLocation.None,
    NoStore = true)]
public sealed class VisitsController : Controller
{
    private readonly IVisitService _visitService;
    private readonly IAvailabilityService _availabilityService;

    public VisitsController(
        IVisitService visitService,
        IAvailabilityService availabilityService)
    {
        _visitService = visitService;
        _availabilityService = availabilityService;
    }

    private string CurrentUserId
        => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? string.Empty;

    [HttpGet]
    public async Task<IActionResult> Index(
        CancellationToken cancellationToken)
    {
        var visits = await _visitService.GetListAsync(
            CurrentUserId,
            cancellationToken);

        return View(visits);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        Guid id,
        CancellationToken cancellationToken)
    {
        var visit = await _visitService.GetByIdAsync(
            id,
            CurrentUserId,
            cancellationToken);

        if (visit is null)
        {
            return NotFound();
        }

        return View(visit);
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<IActionResult> Emergency(
        CancellationToken cancellationToken)
    {
        var model = await BuildEmergencyViewModelAsync(
            new StartEmergencyVisitDto(),
            cancellationToken);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<IActionResult> Emergency(
        EmergencyVisitViewModel model,
        CancellationToken cancellationToken)
    {
        model.Input ??= new StartEmergencyVisitDto();

        if (!ModelState.IsValid)
        {
            var invalidModel = await BuildEmergencyViewModelAsync(
                model.Input,
                cancellationToken);

            return View(invalidModel);
        }

        var result = await _visitService.StartEmergencyVisitAsync(
            model.Input,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                result.Error ?? "Спешният прием не беше регистриран.");

            var retryModel = await BuildEmergencyViewModelAsync(
                model.Input,
                cancellationToken);

            return View(retryModel);
        }

        TempData["SuccessMessage"] = "Спешният прием е започнат.";

        return RedirectToAction(
            nameof(Details),
            new { id = result.VisitId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<IActionResult> MarkArrived(
        Guid appointmentId,
        string? reason,
        CancellationToken cancellationToken)
    {
        var result = await _visitService.MarkAppointmentArrivedAsync(
            appointmentId,
            reason ?? string.Empty,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] =
                result.Error ?? "Пристигането не беше отбелязано.";
        }
        else
        {
            TempData["SuccessMessage"] = "Пациентът е отбелязан като пристигнал.";
        }

        return RedirectToAction(
            nameof(AppointmentsController.Details),
            "Appointments",
            new { id = appointmentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<IActionResult> MarkNoShow(
        Guid appointmentId,
        string reason,
        CancellationToken cancellationToken)
    {
        var result = await _visitService.MarkAppointmentNoShowAsync(
            appointmentId,
            reason,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] =
                result.Error ?? "Неявяването не беше отбелязано.";
        }
        else
        {
            TempData["SuccessMessage"] = "Резервацията е отбелязана като неявяване.";
        }

        return RedirectToAction(
            nameof(AppointmentsController.Details),
            "Appointments",
            new { id = appointmentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<IActionResult> StartFromAppointment(
        Guid appointmentId,
        StartScheduledVisitDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] =
                "Въведи причина за посещението и валидно закъснение.";

            return RedirectToAction(
                nameof(AppointmentsController.Details),
                "Appointments",
                new { id = appointmentId });
        }

        var result = await _visitService.StartScheduledVisitAsync(
            appointmentId,
            dto,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] =
                result.Error ?? "Посещението не беше започнато.";

            return RedirectToAction(
                nameof(AppointmentsController.Details),
                "Appointments",
                new { id = appointmentId });
        }

        TempData["SuccessMessage"] = "Посещението е започнато.";

        return RedirectToAction(
            nameof(Details),
            new { id = result.VisitId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<IActionResult> Complete(
        Guid id,
        string? summaryNotes,
        CancellationToken cancellationToken)
    {
        var result = await _visitService.CompleteVisitAsync(
            id,
            summaryNotes,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] =
                result.Error ?? "Посещението не беше завършено.";
        }
        else
        {
            TempData["SuccessMessage"] = "Посещението е завършено.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<EmergencyVisitViewModel> BuildEmergencyViewModelAsync(
        StartEmergencyVisitDto input,
        CancellationToken cancellationToken)
    {
        var animals = await _visitService.GetActiveAnimalsAsync(
            CurrentUserId,
            cancellationToken);

        var canSelectDoctor = User.IsInRole("Admin");

        var doctors = canSelectDoctor
            ? await _availabilityService.GetDoctorsAsync(
                CurrentUserId,
                cancellationToken)
            : Array.Empty<DoctorScheduleUserDto>();

        return new EmergencyVisitViewModel
        {
            Input = input,
            Animals = animals,
            Doctors = doctors,
            CanSelectDoctor = canSelectDoctor
        };
    }
}