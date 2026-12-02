using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;

namespace VeterinaryClinic.Web.Controllers;

[Authorize(Roles = "Owner")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class CoOwnershipController : Controller
{
    private readonly ICoOwnershipService _coOwnership;
    private readonly IAnimalService _animals;

    public CoOwnershipController(
        ICoOwnershipService coOwnership,
        IAnimalService animals)
    {
        _coOwnership = coOwnership;
        _animals = animals;
    }

    [HttpGet]
    public async Task<IActionResult> Create(
        [FromQuery] Guid animalId,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        if (!await _coOwnership.CanRequestAsync(
                animalId,
                userId,
                cancellationToken))
        {
            return NotFound();
        }

        var animal = await _animals.FindAnimalAsync(
            animalId,
            userId,
            cancellationToken);

        if (animal is null)
        {
            return NotFound();
        }

        ViewData["AnimalId"] = animal.Id;
        ViewData["AnimalName"] = animal.Name;

        return View(new CreateCoOwnershipRequestDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [FromQuery] Guid animalId,
        CreateCoOwnershipRequestDto model,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        if (!await _coOwnership.CanRequestAsync(
                animalId,
                userId,
                cancellationToken))
        {
            return NotFound();
        }

        var animal = await _animals.FindAnimalAsync(
            animalId,
            userId,
            cancellationToken);

        if (animal is null)
        {
            return NotFound();
        }

        ViewData["AnimalId"] = animal.Id;
        ViewData["AnimalName"] = animal.Name;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var result = await _coOwnership.CreateAsync(
                animalId,
                model,
                userId,
                cancellationToken);

            if (!result.Succeeded)
            {
                ModelState.AddModelError(
                    string.Empty,
                    result.Error ?? "Заявката не беше подадена.");

                return View(model);
            }

            TempData["Success"] =
                "Заявката е подадена и чака одобрение от Admin.";

            return RedirectToAction(
                "Details",
                "Animals",
                new { id = animalId });
        }
        catch (ValidationException exception)
        {
            ModelState.AddModelError(
                string.Empty,
                exception.Message);
        }
        catch (ArgumentException exception)
        {
            ModelState.AddModelError(
                string.Empty,
                exception.Message);
        }

        return View(model);
    }
}





