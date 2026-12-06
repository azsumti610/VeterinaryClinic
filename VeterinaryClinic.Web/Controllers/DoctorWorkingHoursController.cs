using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;
using VeterinaryClinic.Web.ViewModels;

namespace VeterinaryClinic.Web.Controllers;

[Authorize(Roles = "Admin,Doctor")]
[ResponseCache(
    Duration = 0,
    Location = ResponseCacheLocation.None,
    NoStore = true)]
public sealed class DoctorWorkingHoursController : Controller
{
    private readonly IDoctorWorkingHoursService _service;

    public DoctorWorkingHoursController(
        IDoctorWorkingHoursService service)
    {
        _service = service;
    }

    private string CurrentUserId
        => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? string.Empty;

    [HttpGet]
    public async Task<IActionResult> Index(
        string? doctorId,
        CancellationToken cancellationToken)
    {
        var doctors = await _service.GetDoctorsAsync(
            CurrentUserId,
            cancellationToken);

        if (doctors.Count == 0)
        {
            if (!User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return View(new DoctorWorkingHoursIndexViewModel
            {
                Doctors = doctors
            });
        }

        var selectedDoctor = string.IsNullOrWhiteSpace(doctorId)
            ? doctors[0]
            : doctors.FirstOrDefault(
                doctor => doctor.DoctorId == doctorId);

        if (selectedDoctor is null)
        {
            return Forbid();
        }

        var hours = await _service.GetAllAsync(
            selectedDoctor.DoctorId,
            CurrentUserId,
            cancellationToken);

        return View(new DoctorWorkingHoursIndexViewModel
        {
            Doctors = doctors,
            SelectedDoctor = selectedDoctor,
            Hours = hours
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(
        string doctorId,
        CancellationToken cancellationToken)
    {
        var doctor = await GetAllowedDoctorAsync(
            doctorId,
            cancellationToken);

        if (doctor is null || !doctor.IsActive)
        {
            return Forbid();
        }

        SetDoctorViewData(doctor);

        return View(new SaveDoctorWorkingHoursDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        string doctorId,
        SaveDoctorWorkingHoursDto dto,
        CancellationToken cancellationToken)
    {
        var doctor = await GetAllowedDoctorAsync(
            doctorId,
            cancellationToken);

        if (doctor is null || !doctor.IsActive)
        {
            return Forbid();
        }

        SetDoctorViewData(doctor);

        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        var result = await _service.CreateAsync(
            doctor.DoctorId,
            dto,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                result.Error ?? "Интервалът не беше добавен.");

            return View(dto);
        }

        TempData["SuccessMessage"] =
            "Лекарският интервал е добавен.";

        return RedirectToAction(
            nameof(Index),
            new { doctorId = doctor.DoctorId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        Guid id,
        CancellationToken cancellationToken)
    {
        var hours = await _service.GetByIdAsync(
            id,
            CurrentUserId,
            cancellationToken);

        if (hours is null)
        {
            return NotFound();
        }

        var doctor = await GetAllowedDoctorAsync(
            hours.DoctorId,
            cancellationToken);

        if (doctor is null || !doctor.IsActive)
        {
            return Forbid();
        }

        SetDoctorViewData(doctor);
        ViewData["WorkingHoursId"] = hours.Id;

        return View(new SaveDoctorWorkingHoursDto
        {
            Day = hours.Day,
            StartTime = hours.StartTime,
            EndTime = hours.EndTime
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        SaveDoctorWorkingHoursDto dto,
        CancellationToken cancellationToken)
    {
        var hours = await _service.GetByIdAsync(
            id,
            CurrentUserId,
            cancellationToken);

        if (hours is null)
        {
            return NotFound();
        }

        var doctor = await GetAllowedDoctorAsync(
            hours.DoctorId,
            cancellationToken);

        if (doctor is null || !doctor.IsActive)
        {
            return Forbid();
        }

        SetDoctorViewData(doctor);
        ViewData["WorkingHoursId"] = hours.Id;

        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        var result = await _service.UpdateAsync(
            hours.Id,
            dto,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                result.Error ?? "Промените не бяха запазени.");

            return View(dto);
        }

        TempData["SuccessMessage"] =
            "Лекарският интервал е обновен.";

        return RedirectToAction(
            nameof(Index),
            new { doctorId = hours.DoctorId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(
        Guid id,
        bool? isActive,
        CancellationToken cancellationToken)
    {
        var hours = await _service.GetByIdAsync(
            id,
            CurrentUserId,
            cancellationToken);

        if (hours is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid || isActive is null)
        {
            TempData["ErrorMessage"] = "Невалидна заявка.";

            return RedirectToAction(
                nameof(Index),
                new { doctorId = hours.DoctorId });
        }

        var result = await _service.SetActiveAsync(
            hours.Id,
            isActive.Value,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] =
                result.Error ?? "Статусът не беше променен.";
        }
        else
        {
            TempData["SuccessMessage"] = isActive.Value
                ? "Лекарският интервал е активиран."
                : "Лекарският интервал е деактивиран.";
        }

        return RedirectToAction(
            nameof(Index),
            new { doctorId = hours.DoctorId });
    }

    private async Task<DoctorScheduleUserDto?>
        GetAllowedDoctorAsync(
            string doctorId,
            CancellationToken cancellationToken)
    {
        var doctors = await _service.GetDoctorsAsync(
            CurrentUserId,
            cancellationToken);

        return doctors.FirstOrDefault(
            doctor => doctor.DoctorId == doctorId);
    }

    private void SetDoctorViewData(
        DoctorScheduleUserDto doctor)
    {
        ViewData["DoctorId"] = doctor.DoctorId;
        ViewData["DoctorUserName"] = doctor.UserName;
    }
}