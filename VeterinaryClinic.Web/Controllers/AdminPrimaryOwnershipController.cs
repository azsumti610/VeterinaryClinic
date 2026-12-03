using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;

namespace VeterinaryClinic.Web.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AdminPrimaryOwnershipController : Controller
{
    private readonly IPrimaryOwnershipService _ownership;

    public AdminPrimaryOwnershipController(
        IPrimaryOwnershipService ownership)
    {
        _ownership = ownership;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        CancellationToken cancellationToken)
    {
        var adminId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(adminId))
        {
            return Challenge();
        }

        if (search?.Length > 100)
        {
            return BadRequest(
                "Търсенето може да е до 100 символа.");
        }

        search = search?.Trim();

        var animals = await _ownership.SearchAsync(
            adminId,
            search,
            cancellationToken);

        ViewData["Search"] = search;

        return View(animals);
    }

    [HttpGet]
    public async Task<IActionResult> Manage(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var adminId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(adminId))
        {
            return Challenge();
        }

        var details = await _ownership.GetDetailsAsync(
            id,
            adminId,
            cancellationToken);

        if (details is null)
        {
            return NotFound();
        }

        ViewData["OwnershipDetails"] = details;

        return View(new ChangePrimaryOwnerDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Manage(
        [FromRoute] Guid id,
        ChangePrimaryOwnerDto model,
        CancellationToken cancellationToken)
    {
        var adminId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(adminId))
        {
            return Challenge();
        }

        var details = await _ownership.GetDetailsAsync(
            id,
            adminId,
            cancellationToken);

        if (details is null)
        {
            return NotFound();
        }

        ViewData["OwnershipDetails"] = details;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _ownership.ChangeAsync(
            id,
            model,
            adminId,
            cancellationToken);

        if (result.Succeeded)
        {
            TempData["Success"] =
                "Основният собственик е сменен. " +
                "Промяната е записана в историята.";

            return RedirectToAction(
                nameof(Manage),
                new { id });
        }

        ModelState.AddModelError(
            string.Empty,
            result.Error ?? "Промяната не беше извършена.");

        var refreshedDetails = await _ownership.GetDetailsAsync(
            id,
            adminId,
            cancellationToken);

        if (refreshedDetails is null)
        {
            return NotFound();
        }

        ViewData["OwnershipDetails"] = refreshedDetails;

        return View(model);
    }
}