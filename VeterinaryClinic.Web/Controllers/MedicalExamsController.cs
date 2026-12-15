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
public sealed class MedicalExamsController : Controller
{
    private readonly IMedicalExamService _medicalExamService;
    private readonly IVisitService _visitService;

    public MedicalExamsController(
        IMedicalExamService medicalExamService,
        IVisitService visitService)
    {
        _medicalExamService = medicalExamService;
        _visitService = visitService;
    }

    private string CurrentUserId
        => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? string.Empty;

    [HttpGet]
    public async Task<IActionResult> ForVisit(
        Guid visitId,
        CancellationToken cancellationToken)
    {
        var visit = await _visitService.GetByIdAsync(
            visitId,
            CurrentUserId,
            cancellationToken);

        if (visit is null)
        {
            return NotFound();
        }

        var exam = await _medicalExamService.GetByVisitIdAsync(
            visitId,
            CurrentUserId,
            cancellationToken);

        var draftForm = exam is null
            ? new SaveMedicalExamDto()
            : ToForm(exam);

        var model = new MedicalExamPageViewModel
        {
            VisitId = visit.Id,
            AnimalId = visit.AnimalId,
            AnimalName = visit.AnimalName,
            IsDoctor = User.IsInRole("Doctor"),
            IsStaff = User.IsInRole("Doctor") || User.IsInRole("Admin"),
            Exam = exam,
            DraftForm = draftForm,
            AmendForm = new AmendMedicalExamDto
            {
                Exam = exam is null ? new SaveMedicalExamDto() : ToForm(exam)
            }
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDraft(
        Guid visitId,
        [Bind(Prefix = "DraftForm")] SaveMedicalExamDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _medicalExamService.SaveDraftAsync(
            visitId,
            dto,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? "Черновата на прегледа е запазена."
                : result.Error ?? "Грешка при запазване на прегледа.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Finalize(
        Guid visitId,
        CancellationToken cancellationToken)
    {
        var result = await _medicalExamService.FinalizeAsync(
            visitId,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? "Прегледът е финализиран."
                : result.Error ?? "Прегледът не можа да бъде финализиран.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Amend(
        Guid visitId,
        [Bind(Prefix = "AmendForm")] AmendMedicalExamDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _medicalExamService.AmendAsync(
            visitId,
            dto,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? "Корекцията е запазена и предходната версия е архивирана."
                : result.Error ?? "Корекцията не можа да бъде запазена.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPublished(
        Guid visitId,
        bool publish,
        CancellationToken cancellationToken)
    {
        var result = await _medicalExamService.SetPublishedAsync(
            visitId,
            publish,
            CurrentUserId,
            cancellationToken);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? (publish
                    ? "Прегледът е публикуван и вече е видим за собственика."
                    : "Публикацията на прегледа е оттеглена.")
                : result.Error ?? "Грешка при промяна на видимостта.";

        return RedirectToAction(nameof(ForVisit), new { visitId });
    }

    private static SaveMedicalExamDto ToForm(MedicalExamDto exam)
        => new()
        {
            ChiefComplaint = exam.ChiefComplaint,
            Anamnesis = exam.Anamnesis,
            ClinicalFindings = exam.ClinicalFindings,
            TemperatureC = exam.TemperatureC,
            WeightKg = exam.WeightKg,
            HeartRateBpm = exam.HeartRateBpm,
            RespiratoryRateRpm = exam.RespiratoryRateRpm,
            Conclusion = exam.Conclusion,
            Recommendations = exam.Recommendations
        };
}