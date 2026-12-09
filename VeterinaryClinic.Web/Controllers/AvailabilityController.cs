using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
public sealed class AvailabilityController : Controller
{
    private readonly IAvailabilityService _service;
    private readonly ClinicTimeZone _clinicTimeZone;

    public AvailabilityController(
        IAvailabilityService service,
        ClinicTimeZone clinicTimeZone)
    {
        _service = service;
        _clinicTimeZone = clinicTimeZone;
    }

    private string CurrentUserId
        => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? string.Empty;

    [HttpGet]
    public async Task<IActionResult> Index(
        [Bind(Prefix = "Query")] FindAvailableSlotsDto query,
        bool search,
        CancellationToken cancellationToken)
    {
        if (!search)
        {
            ModelState.Clear();

            query = new FindAvailableSlotsDto
            {
                Date = DateOnly.FromDateTime(
                    _clinicTimeZone.ToLocal(DateTimeOffset.UtcNow))
            };
        }

        var services = await _service.GetServicesAsync(
            CurrentUserId,
            cancellationToken);

        var doctors = await _service.GetDoctorsAsync(
            CurrentUserId,
            cancellationToken);

        IReadOnlyList<AvailableSlotDto> slots =
            Array.Empty<AvailableSlotDto>();

        if (search && ModelState.IsValid)
        {
            var result = await _service.FindAsync(
                query,
                CurrentUserId,
                cancellationToken);

            if (!result.Succeeded)
            {
                ModelState.AddModelError(
                    string.Empty,
                    result.Error ?? "Търсенето не беше успешно.");
            }
            else
            {
                slots = result.Slots;
            }
        }

        return View(new AvailabilityIndexViewModel
        {
            Query = query,
            Services = services,
            Doctors = doctors,
            HasSearched = search,
            Slots = slots
        });
    }
}