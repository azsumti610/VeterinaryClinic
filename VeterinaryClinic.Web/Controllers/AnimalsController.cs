using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;
using VeterinaryClinic.Web.ViewModels.Animals;

namespace VeterinaryClinic.Web.Controllers;

[Authorize(Roles = "Owner")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AnimalsController : Controller
{
    private readonly IAnimalService _animals;
    private readonly ILogger<AnimalsController> _logger;
    private readonly ICoOwnershipService _coOwnership;

    public AnimalsController(
        IAnimalService animals,
        ILogger<AnimalsController> logger,
        ICoOwnershipService coOwnership)
    {
        _animals = animals;
        _logger = logger;
        _coOwnership = coOwnership;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return Challenge();
        }

        if (search?.Length > 100)
        {
            return BadRequest(
                "Търсенето може да съдържа до 100 символа.");
        }

        search = search?.Trim();

        var animals = await _animals.GetMyAnimalsAsync(
            ownerId,
            search,
            cancellationToken);

        return View(new AnimalListViewModel
        {
            Search = search,
            Animals = animals
        });
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateAnimalDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateAnimalDto model,
        CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var animal = await _animals.AddAnimalAsync(
                model,
                ownerId,
                cancellationToken);

            TempData["Success"] =
                "Животното е добавено успешно.";

            return RedirectToAction(
                nameof(Details),
                new { id = animal.Id });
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
        catch (InvalidOperationException exception)
        {
            _logger.LogWarning(
                exception,
                "Animal creation was rejected.");

            ModelState.AddModelError(
                string.Empty,
                "Животното не беше записано. " +
                "Провери дали профилът ти е активен собственик.");
        }

        return View(model);
    }
    [HttpGet]
    public async Task<IActionResult> Edit(
    [FromRoute] Guid id,
    CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return Challenge();
        }

        var animal = await _animals.FindAnimalAsync(
            id,
            ownerId,
            cancellationToken);

        if (animal is null)
        {
            return NotFound();
        }

        ViewData["AnimalId"] = animal.Id;

        return View(new EditAnimalDto
        {
            Name = animal.Name,
            Species = animal.Species,
            Breed = animal.Breed,
            DateOfBirth = animal.DateOfBirth,
            Sex = animal.Sex,
            DistinguishingMarks = animal.DistinguishingMarks,
            HealthNotes = animal.HealthNotes
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        [FromRoute] Guid id,
        EditAnimalDto model,
        CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return Challenge();
        }

        var animal = await _animals.FindAnimalAsync(
            id,
            ownerId,
            cancellationToken);

        if (animal is null)
        {
            return NotFound();
        }

        ViewData["AnimalId"] = animal.Id;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var updated = await _animals.EditAnimalAsync(
                id,
                model,
                ownerId,
                cancellationToken);

            if (!updated)
            {
                return NotFound();
            }

            TempData["Success"] =
                "Данните на животното са обновени успешно.";

            return RedirectToAction(
                nameof(Details),
                new { id });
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
        catch (InvalidOperationException exception)
        {
            _logger.LogWarning(
                exception,
                "Animal update was rejected.");

            ModelState.AddModelError(
                string.Empty,
                "Промените не бяха записани. Опитай отново.");
        }

        return View(model);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(
    [FromRoute] Guid id,
    CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return Challenge();
        }

        try
        {
            var deleted = await _animals.DeleteAnimalAsync(
                id,
                ownerId,
                cancellationToken);

            if (!deleted)
            {
                return NotFound();
            }

            TempData["Success"] =
                "Животното беше изтрито успешно.";

            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException exception)
        {
            TempData["Error"] = exception.Message;

            return RedirectToAction(
                nameof(Details),
                new { id });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        Guid id,
        CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return Challenge();
        }

        var animal = await _animals.FindAnimalAsync(
            id,
            ownerId,
            cancellationToken);

        if (animal is null)
        {
            return NotFound();
        }

        ViewData["CanRequestCoOwnership"] =
    await _coOwnership.CanRequestAsync(
        id,
        ownerId,
        cancellationToken);

        return View(animal);
    }
}