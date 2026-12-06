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
public sealed class DoctorAbsencesController : Controller
{
    private readonly IDoctorAbsenceService _service;

    public DoctorAbsencesController(
        IDoctorAbsenceService service)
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

            return View(new DoctorAbsencesIndexViewModel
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

        var absences = await _service.GetAllAsync(
            selectedDoctor.DoctorId,
            CurrentUserId,
            cancellationToken);

        return View(new DoctorAbsencesIndexViewModel
        {
            Doctors = doctors,
            SelectedDoctor = selectedDoctor,
            Absences = absences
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

        return View(new SaveDoctorAbsenceDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        string doctorId,
        SaveDoctorAbsenceDto dto,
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
                result.Error ?? "Отсъствието не беше добавено.");

            return View(dto);
        }

        TempData["SuccessMessage"] = "Отсъствието е добавено.";

        return RedirectToAction(
            nameof(Index),
            new { doctorId = doctor.DoctorId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        Guid id,
        CancellationToken cancellationToken)
    {
        var absence = await _service.GetByIdAsync(
            id,
            CurrentUserId,
            cancellationToken);

        if (absence is null)
        {
            return NotFound();
        }

        var doctor = await GetAllowedDoctorAsync(
            absence.DoctorId,
            cancellationToken);

        if (doctor is null || !doctor.IsActive)
        {
            return Forbid();
        }

        SetDoctorViewData(doctor);
        ViewData["AbsenceId"] = absence.Id;

        return View(new SaveDoctorAbsenceDto
        {
            StartsAtLocal = absence.StartsAtLocal,
            EndsAtLocal = absence.EndsAtLocal,
            Reason = absence.Reason
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        SaveDoctorAbsenceDto dto,
        CancellationToken cancellationToken)
    {
        var absence = await _service.GetByIdAsync(
            id,
            CurrentUserId,
            cancellationToken);

        if (absence is null)
        {
            return NotFound();
        }

        var doctor = await GetAllowedDoctorAsync(
            absence.DoctorId,
            cancellationToken);

        if (doctor is null || !doctor.IsActive)
        {
            return Forbid();
        }

        SetDoctorViewData(doctor);
        ViewData["AbsenceId"] = absence.Id;

        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        var result = await _service.UpdateAsync(
            absence.Id,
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

        TempData["SuccessMessage"] = "Отсъствието е обновено.";

        return RedirectToAction(
            nameof(Index),
            new { doctorId = absence.DoctorId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(
        Guid id,
        bool? isActive,
        CancellationToken cancellationToken)
    {
        var absence = await _service.GetByIdAsync(
            id,
            CurrentUserId,
            cancellationToken);

        if (absence is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid || isActive is null)
        {
            TempData["ErrorMessage"] = "Невалидна заявка.";

            return RedirectToAction(
                nameof(Index),
                new { doctorId = absence.DoctorId });
        }

        var result = await _service.SetActiveAsync(
            absence.Id,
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
                ? "Отсъствието е активирано."
                : "Отсъствието е деактивирано.";
        }

        return RedirectToAction(
            nameof(Index),
            new { doctorId = absence.DoctorId });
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