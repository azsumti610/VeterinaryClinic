using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;

namespace VeterinaryClinic.Web.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(
    Duration = 0,
    Location = ResponseCacheLocation.None,
    NoStore = true)]
public sealed class AdminClinicWorkingHoursController : Controller
{
    private readonly IClinicWorkingHoursAdministrationService _service;

    public AdminClinicWorkingHoursController(
        IClinicWorkingHoursAdministrationService service)
    {
        _service = service;
    }

    private string CurrentUserId
        => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? string.Empty;

    [HttpGet]
    public async Task<IActionResult> Index(
        CancellationToken cancellationToken)
    {
        var hours = await _service.GetAllAsync(
            CurrentUserId,
            cancellationToken);

        return View(hours);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new SaveClinicWorkingHoursDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        SaveClinicWorkingHoursDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        var result = await _service.CreateAsync(
            dto,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                result.Error ?? "Работното време не беше добавено.");

            return View(dto);
        }

        TempData["SuccessMessage"] = "Работното време е добавено.";

        return RedirectToAction(nameof(Index));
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

        ViewData["WorkingHoursId"] = hours.Id;

        return View(new SaveClinicWorkingHoursDto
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
        SaveClinicWorkingHoursDto dto,
        CancellationToken cancellationToken)
    {
        ViewData["WorkingHoursId"] = id;

        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        var result = await _service.UpdateAsync(
            id,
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

        TempData["SuccessMessage"] = "Работното време е обновено.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(
        Guid id,
        bool? isActive,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || isActive is null)
        {
            TempData["ErrorMessage"] = "Невалидна заявка.";

            return RedirectToAction(nameof(Index));
        }

        var result = await _service.SetActiveAsync(
            id,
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
                ? "Интервалът е активиран."
                : "Интервалът е деактивиран.";
        }

        return RedirectToAction(nameof(Index));
    }
}