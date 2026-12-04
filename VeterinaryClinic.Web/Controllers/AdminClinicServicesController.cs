using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;

namespace VeterinaryClinic.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    [ResponseCache(
     Duration = 0,
     Location = ResponseCacheLocation.None,
     NoStore = true)]
    public sealed class AdminClinicServicesController : Controller
    {
        private readonly IClinicServiceAdministrationService _service;
        public AdminClinicServicesController(
            IClinicServiceAdministrationService service)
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
            var services = await _service.GetAllAsync(
                CurrentUserId,
                cancellationToken);
            return View(services);
        }
        [HttpGet]
        public IActionResult Create()
        {
            return View(new SaveClinicServiceDto());
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            SaveClinicServiceDto dto,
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
                    result.Error ?? "Услугата не беше добавена.");
                return View(dto);
            }
            TempData["SuccessMessage"] = "Услугата е добавена.";
            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> Edit(
            Guid id,
            CancellationToken cancellationToken)
        {
            var service = await _service.GetByIdAsync(
                id,
                CurrentUserId,
                cancellationToken);
            if (service is null)
            {
                return NotFound();
            }
            ViewData["ServiceId"] = service.Id;
            return View(new SaveClinicServiceDto
            {
                Name = service.Name,
                Type = service.Type,
                DurationMinutes = service.DurationMinutes,
                BufferMinutes = service.BufferMinutes
            });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            Guid id,
            SaveClinicServiceDto dto,
            CancellationToken cancellationToken)
        {
            ViewData["ServiceId"] = id;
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
            TempData["SuccessMessage"] = "Услугата е обновена.";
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
                    ? "Услугата е активирана."
                    : "Услугата е деактивирана.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
