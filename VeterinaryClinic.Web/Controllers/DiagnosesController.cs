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
public sealed class DiagnosesController : Controller
{
    private readonly IDiagnosisAndCaseService _diagnosisAndCaseService;

    public DiagnosesController(
        IDiagnosisAndCaseService diagnosisAndCaseService)
    {
        _diagnosisAndCaseService = diagnosisAndCaseService;
    }

    private string CurrentUserId
        => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? string.Empty;

    [HttpGet]
    public async Task<IActionResult> ForVisit(
        Guid visitId,
        CancellationToken cancellationToken)
    {
        var model = await _diagnosisAndCaseService.GetForVisitAsync(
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
    public async Task<IActionResult> AddDiagnosis(
        Guid visitId,
        CreateDiagnosisDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _diagnosisAndCaseService.AddDiagnosisAsync(
            visitId,
            dto,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? "Диагнозата е добавена."
                : result.Error ?? "Грешка при добавяне на диагнозата.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDiagnosisType(
        Guid visitId,
        Guid diagnosisId,
        DiagnosisType newType,
        string? notes,
        CancellationToken cancellationToken)
    {
        var result = await _diagnosisAndCaseService.UpdateDiagnosisTypeAsync(
            diagnosisId,
            newType,
            notes,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? "Статусът на диагнозата е обновен."
                : result.Error ?? "Грешка при обновяване на диагнозата.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDiagnosisPublished(
        Guid visitId,
        Guid diagnosisId,
        bool publish,
        CancellationToken cancellationToken)
    {
        var result = await _diagnosisAndCaseService.SetDiagnosisPublishedAsync(
            diagnosisId,
            publish,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? (publish
                    ? "Диагнозата е публикувана за собственика."
                    : "Публикацията на диагнозата е оттеглена.")
                : result.Error ?? "Грешка при промяна на видимостта.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCase(
        Guid visitId,
        CreateMedicalCaseDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _diagnosisAndCaseService.CreateCaseAsync(
            visitId,
            dto,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? "Медицинският случай е създаден и свързан с посещението."
                : result.Error ?? "Грешка при създаване на случая.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LinkVisitToCase(
        Guid visitId,
        Guid medicalCaseId,
        CancellationToken cancellationToken)
    {
        var result = await _diagnosisAndCaseService.LinkVisitToCaseAsync(
            visitId,
            medicalCaseId,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? "Посещението е свързано към медицинския случай."
                : result.Error ?? "Грешка при свързване към случая.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CloseCase(
        Guid visitId,
        Guid medicalCaseId,
        string? closeNotes,
        CancellationToken cancellationToken)
    {
        var result = await _diagnosisAndCaseService.CloseCaseAsync(
            medicalCaseId,
            closeNotes,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? "Медицинският случай е приключен."
                : result.Error ?? "Грешка при приключване на случая.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReopenCase(
        Guid visitId,
        Guid medicalCaseId,
        string reason,
        CancellationToken cancellationToken)
    {
        var result = await _diagnosisAndCaseService.ReopenCaseAsync(
            medicalCaseId,
            reason,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? "Медицинският случай е отворен повторно."
                : result.Error ?? "Грешка при повторно отваряне на случая.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }
}