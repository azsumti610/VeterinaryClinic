using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;
using VeterinaryClinic.Domain.Entities;

namespace VeterinaryClinic.Web.Controllers;

[Authorize(Roles = "Admin,Doctor,Owner")]
[ResponseCache(
    Duration = 0,
    Location = ResponseCacheLocation.None,
    NoStore = true)]
public sealed class TreatmentsController : Controller
{
    private readonly ITreatmentService _treatmentService;

    public TreatmentsController(ITreatmentService treatmentService)
    {
        _treatmentService = treatmentService;
    }

    private string CurrentUserId
        => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? string.Empty;

    [HttpGet]
    public async Task<IActionResult> ForVisit(
        Guid visitId,
        CancellationToken cancellationToken)
    {
        var model = await _treatmentService.GetForVisitAsync(
            visitId,
            CurrentUserId,
            cancellationToken);

        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPrescription(
        Guid visitId,
        CreatePrescriptionDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _treatmentService.AddPrescriptionAsync(
            visitId,
            dto,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? "Предписанието е добавено."
                : result.Error ?? "Грешка при добавяне на предписанието.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePrescriptionStatus(
        Guid visitId,
        Guid prescriptionId,
        PrescriptionStatus status,
        CancellationToken cancellationToken)
    {
        var result = await _treatmentService.UpdatePrescriptionStatusAsync(
            prescriptionId,
            status,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? "Статусът на предписанието е обновен."
                : result.Error ?? "Грешка при обновяване на статуса.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPrescriptionPublished(
        Guid visitId,
        Guid prescriptionId,
        bool publish,
        CancellationToken cancellationToken)
    {
        var result = await _treatmentService.SetPrescriptionPublishedAsync(
            prescriptionId,
            publish,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? (publish ? "Предписанието е публикувано." : "Публикацията е оттеглена.")
                : result.Error ?? "Грешка при промяна на видимостта.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordAdministration(
        Guid visitId,
        CreateTreatmentAdministrationDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _treatmentService.RecordAdministrationAsync(
            visitId,
            dto,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? "Реалното приложение е отчетено."
                : result.Error ?? "Грешка при отчитане на приложението.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAdministrationPublished(
        Guid visitId,
        Guid administrationId,
        bool publish,
        CancellationToken cancellationToken)
    {
        var result = await _treatmentService.SetAdministrationPublishedAsync(
            administrationId,
            publish,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? (publish ? "Приложението е публикувано." : "Публикацията е оттеглена.")
                : result.Error ?? "Грешка при промяна на видимостта.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }
}