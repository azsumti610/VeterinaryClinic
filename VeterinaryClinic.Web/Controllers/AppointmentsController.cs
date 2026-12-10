using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Globalization;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;
using VeterinaryClinic.Infrastructure;
using VeterinaryClinic.Web.ViewModels;

namespace VeterinaryClinic.Web.Controllers;

[Authorize(Roles = "Admin,Doctor,Owner")]
[ResponseCache(
    Duration = 0,
    Location = ResponseCacheLocation.None,
    NoStore = true)]
public sealed class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly IAvailabilityService _availabilityService;
    private readonly IVisitService _visitService;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IAvailabilityService availabilityService,
        IVisitService visitService)
    {
        _appointmentService = appointmentService;
        _availabilityService = availabilityService;
        _visitService = visitService;
    }

    private string CurrentUserId
        => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? string.Empty;

    [HttpGet]
    public async Task<IActionResult> Index(
        CancellationToken cancellationToken)
    {
        var appointments = await _appointmentService.GetListAsync(
            CurrentUserId,
            cancellationToken);

        return View(appointments);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        Guid id,
        CancellationToken cancellationToken)
    {
        var appointment = await _appointmentService.GetDetailsAsync(
            id,
            CurrentUserId,
            cancellationToken);

        if (appointment is null)
        {
            return NotFound();
        }
        ViewData["VisitId"] = await _visitService.GetVisitIdByAppointmentAsync(
    id,
    CurrentUserId,
    cancellationToken);

        return View(appointment);
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Owner")]
    public async Task<IActionResult> Create(
        Guid? serviceId,
        string? doctorId,
        string? startsAtLocal,
        CancellationToken cancellationToken)
    {
        DateTime? parsedStart = null;

        if (!string.IsNullOrWhiteSpace(startsAtLocal)
            && DateTime.TryParseExact(
                startsAtLocal,
                "yyyy-MM-ddTHH:mm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var dt))
        {
            parsedStart = dt;
        }

        var input = new CreateAppointmentDto
        {
            ServiceId = serviceId ?? Guid.Empty,
            DoctorId = doctorId ?? string.Empty,
            StartsAtLocal = parsedStart
        };

        var model = await BuildCreateViewModelAsync(
            input,
            cancellationToken);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Owner")]
    public async Task<IActionResult> Create(
        CreateAppointmentViewModel model,
        CancellationToken cancellationToken)
    {
        model.Input ??= new CreateAppointmentDto();

        if (!ModelState.IsValid)
        {
            var invalidModel = await BuildCreateViewModelAsync(
                model.Input,
                cancellationToken);

            return View(invalidModel);
        }

        var result = await _appointmentService.CreateAsync(
            model.Input,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                result.Error ?? "Резервацията не беше създадена.");

            var retryModel = await BuildCreateViewModelAsync(
                model.Input,
                cancellationToken);

            return View(retryModel);
        }

        TempData["SuccessMessage"] = "Резервацията е създадена.";

        return RedirectToAction(
            nameof(Details),
            new { id = result.AppointmentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<IActionResult> Approve(
        Guid id,
        string reason,
        CancellationToken cancellationToken)
    {
        var result = await _appointmentService.ApproveAsync(
            id,
            reason,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] =
                result.Error ?? "Резервацията не беше одобрена.";
        }
        else
        {
            TempData["SuccessMessage"] = "Резервацията е одобрена.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<IActionResult> Reject(
        Guid id,
        string reason,
        CancellationToken cancellationToken)
    {
        var result = await _appointmentService.RejectAsync(
            id,
            reason,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] =
                result.Error ?? "Резервацията не беше отказана.";
        }
        else
        {
            TempData["SuccessMessage"] = "Резервацията е отказана.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(
        Guid id,
        string reason,
        CancellationToken cancellationToken)
    {
        var result = await _appointmentService.CancelAsync(
            id,
            reason,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] =
                result.Error ?? "Резервацията не беше отменена.";
        }
        else
        {
            TempData["SuccessMessage"] = "Резервацията е отменена.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(
    Guid id,
    CancellationToken cancellationToken)
    {
        var result = await _appointmentService.DeleteAsync(
            id,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] =
                result.Error ?? "Резервацията не беше изтрита.";
        }
        else
        {
            TempData["SuccessMessage"] =
                "Резервацията беше изтрита окончателно.";

            return RedirectToAction(nameof(Index));
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Reschedule(
        Guid id,
        CancellationToken cancellationToken)
    {
        var appointment = await _appointmentService.GetDetailsAsync(
            id,
            CurrentUserId,
            cancellationToken);

        if (appointment is null)
        {
            return NotFound();
        }

        if (!appointment.CanCancelOrReschedule)
        {
            TempData["ErrorMessage"] =
                "Тази резервация не може да бъде преместена.";

            return RedirectToAction(nameof(Details), new { id });
        }

        var doctors = await _availabilityService.GetDoctorsAsync(
            CurrentUserId,
            cancellationToken);

        return View(new RescheduleAppointmentViewModel
        {
            AppointmentId = appointment.Id,
            Appointment = appointment,
            Doctors = doctors,
            Input = new RescheduleAppointmentDto
            {
                DoctorId = appointment.DoctorId,
                StartsAtLocal = appointment.StartsAtLocal
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(
        Guid id,
        RescheduleAppointmentViewModel model,
        CancellationToken cancellationToken)
    {
        model.Input ??= new RescheduleAppointmentDto();

        var appointment = await _appointmentService.GetDetailsAsync(
            id,
            CurrentUserId,
            cancellationToken);

        if (appointment is null)
        {
            return NotFound();
        }

        var doctors = await _availabilityService.GetDoctorsAsync(
            CurrentUserId,
            cancellationToken);

        if (!ModelState.IsValid)
        {
            model.AppointmentId = id;
            model.Appointment = appointment;
            model.Doctors = doctors;
            return View(model);
        }

        var result = await _appointmentService.RescheduleAsync(
            id,
            model.Input,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                result.Error ?? "Резервацията не беше преместена.");

            model.AppointmentId = id;
            model.Appointment = appointment;
            model.Doctors = doctors;
            return View(model);
        }

        TempData["SuccessMessage"] = "Резервацията е преместена.";

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<CreateAppointmentViewModel>
        BuildCreateViewModelAsync(
            CreateAppointmentDto input,
            CancellationToken cancellationToken)
    {
        var animals = await _appointmentService.GetBookableAnimalsAsync(
            CurrentUserId,
            cancellationToken);

        var services = await _availabilityService.GetServicesAsync(
            CurrentUserId,
            cancellationToken);

        var doctors = await _availabilityService.GetDoctorsAsync(
            CurrentUserId,
            cancellationToken);

        return new CreateAppointmentViewModel
        {
            Input = input,
            Animals = animals,
            Services = services,
            Doctors = doctors
        };
    }
}