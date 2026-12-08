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
public sealed class WorkingHoursExceptionsController : Controller
{
    private readonly IWorkingHoursExceptionService _service;

    public WorkingHoursExceptionsController(
        IWorkingHoursExceptionService service)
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
        var isAdmin = User.IsInRole("Admin");
        var doctors = await _service.GetDoctorsAsync(
            CurrentUserId,
            cancellationToken);

        string? selectedDoctorId;
        string scopeTitle;
        bool canModify;

        if (isAdmin)
        {
            if (string.IsNullOrWhiteSpace(doctorId))
            {
                selectedDoctorId = null;
                scopeTitle = "Цялата клиника";
                canModify = true;
            }
            else
            {
                var doctor = doctors.FirstOrDefault(
                    item => item.DoctorId == doctorId);

                if (doctor is null)
                {
                    return Forbid();
                }

                selectedDoctorId = doctor.DoctorId;
                scopeTitle = doctor.UserName;
                canModify = doctor.IsActive;
            }
        }
        else
        {
            if (doctors.Count == 0)
            {
                return Forbid();
            }

            var ownDoctor = doctors[0];

            if (!string.IsNullOrWhiteSpace(doctorId)
                && doctorId != ownDoctor.DoctorId)
            {
                return Forbid();
            }

            selectedDoctorId = ownDoctor.DoctorId;
            scopeTitle = ownDoctor.UserName;
            canModify = ownDoctor.IsActive;
        }

        var exceptions = await _service.GetAllAsync(
            selectedDoctorId,
            CurrentUserId,
            cancellationToken);

        return View(new WorkingHoursExceptionsIndexViewModel
        {
            CanManageClinic = isAdmin,
            Doctors = doctors,
            SelectedDoctorId = selectedDoctorId,
            SelectedScopeTitle = scopeTitle,
            CanModifySelectedScope = canModify,
            Exceptions = exceptions
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(
        string? doctorId,
        CancellationToken cancellationToken)
    {
        var scope = await ResolveWritableScopeAsync(
            doctorId,
            cancellationToken);

        if (scope is null)
        {
            return Forbid();
        }

        SetScopeViewData(scope.Value.DoctorId, scope.Value.Title);

        return View(new SaveWorkingHoursExceptionDto
        {
            Date = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        string? doctorId,
        SaveWorkingHoursExceptionDto dto,
        CancellationToken cancellationToken)
    {
        var scope = await ResolveWritableScopeAsync(
            doctorId,
            cancellationToken);

        if (scope is null)
        {
            return Forbid();
        }

        SetScopeViewData(scope.Value.DoctorId, scope.Value.Title);

        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        var result = await _service.CreateAsync(
            scope.Value.DoctorId,
            dto,
            CurrentUserId,
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                result.Error ?? "Изключението не беше добавено.");

            return View(dto);
        }

        TempData["SuccessMessage"] = "Изключението е добавено.";

        return RedirectToAction(
            nameof(Index),
            new { doctorId = scope.Value.DoctorId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        Guid id,
        CancellationToken cancellationToken)
    {
        var exception = await _service.GetByIdAsync(
            id,
            CurrentUserId,
            cancellationToken);

        if (exception is null)
        {
            return NotFound();
        }

        var scope = await ResolveWritableScopeAsync(
            exception.DoctorId,
            cancellationToken);

        if (scope is null)
        {
            return Forbid();
        }

        SetScopeViewData(scope.Value.DoctorId, scope.Value.Title);
        ViewData["ExceptionId"] = exception.Id;

        return View(new SaveWorkingHoursExceptionDto
        {
            Date = exception.Date,
            IsClosed = exception.IsClosed,
            StartTime = exception.StartTime,
            EndTime = exception.EndTime,
            Reason = exception.Reason
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        SaveWorkingHoursExceptionDto dto,
        CancellationToken cancellationToken)
    {
        var exception = await _service.GetByIdAsync(
            id,
            CurrentUserId,
            cancellationToken);

        if (exception is null)
        {
            return NotFound();
        }

        var scope = await ResolveWritableScopeAsync(
            exception.DoctorId,
            cancellationToken);

        if (scope is null)
        {
            return Forbid();
        }

        SetScopeViewData(scope.Value.DoctorId, scope.Value.Title);
        ViewData["ExceptionId"] = exception.Id;

        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        var result = await _service.UpdateAsync(
            exception.Id,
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

        TempData["SuccessMessage"] = "Изключението е обновено.";

        return RedirectToAction(
            nameof(Index),
            new { doctorId = exception.DoctorId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(
        Guid id,
        bool? isActive,
        CancellationToken cancellationToken)
    {
        var exception = await _service.GetByIdAsync(
            id,
            CurrentUserId,
            cancellationToken);

        if (exception is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid || isActive is null)
        {
            TempData["ErrorMessage"] = "Невалидна заявка.";

            return RedirectToAction(
                nameof(Index),
                new { doctorId = exception.DoctorId });
        }

        var result = await _service.SetActiveAsync(
            exception.Id,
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
                ? "Изключението е активирано."
                : "Изключението е деактивирано.";
        }

        return RedirectToAction(
            nameof(Index),
            new { doctorId = exception.DoctorId });
    }

    private async Task<(string? DoctorId, string Title)?>
        ResolveWritableScopeAsync(
            string? doctorId,
            CancellationToken cancellationToken)
    {
        var isAdmin = User.IsInRole("Admin");

        if (string.IsNullOrWhiteSpace(doctorId))
        {
            return isAdmin
                ? (null, "Цялата клиника")
                : null;
        }

        var doctors = await _service.GetDoctorsAsync(
            CurrentUserId,
            cancellationToken);

        var doctor = doctors.FirstOrDefault(
            item => item.DoctorId == doctorId && item.IsActive);

        return doctor is null
            ? null
            : (doctor.DoctorId, doctor.UserName);
    }

    private void SetScopeViewData(string? doctorId, string title)
    {
        ViewData["DoctorId"] = doctorId;
        ViewData["ScopeTitle"] = title;
    }
}