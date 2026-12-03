using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Data;
using VeterinaryClinic.Infrastructure.Identity;

namespace VeterinaryClinic.Infrastructure.Services;

public sealed class PrimaryOwnershipService
    : IPrimaryOwnershipService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<PrimaryOwnershipService> _logger;

    public PrimaryOwnershipService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        ILogger<PrimaryOwnershipService> logger)
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<IReadOnlyList<PrimaryOwnerManagementDto>>
        SearchAsync(
            string actingAdminId,
            string? search = null,
            CancellationToken cancellationToken = default)
    {
        if (!await IsActiveAdminAsync(actingAdminId))
        {
            return Array.Empty<PrimaryOwnerManagementDto>();
        }

        search = search?.Trim();

        if (search?.Length > 100)
        {
            throw new ArgumentException(
                "Търсенето може да е до 100 символа.",
                nameof(search));
        }

        var query = GetAnimalsQuery();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search;

            query = query.Where(item =>
                item.AnimalName.Contains(term) ||
                item.Species.Contains(term) ||
                (item.CurrentPrimaryOwnerUserName != null &&
                 item.CurrentPrimaryOwnerUserName.Contains(term)));
        }

        return await query
            .OrderBy(item => item.AnimalName)
            .ThenBy(item => item.AnimalId)
            .ToListAsync(cancellationToken);
    }

    public async Task<PrimaryOwnerManagementDto?> GetDetailsAsync(
        Guid animalId,
        string actingAdminId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsActiveAdminAsync(actingAdminId))
        {
            return null;
        }

        var animal = await GetAnimalsQuery()
            .FirstOrDefaultAsync(
                item => item.AnimalId == animalId,
                cancellationToken);

        if (animal is null)
        {
            return null;
        }

        var candidates = await (
            from link in _context.AnimalOwnerships.AsNoTracking()
            join owner in GetActiveOwnersQuery()
                on link.OwnerId equals owner.Id
            where link.AnimalId == animalId &&
                  link.IsActive &&
                  !link.IsPrimary
            orderby owner.UserName, owner.Id
            select new PrimaryOwnerCandidateDto
            {
                OwnerId = owner.Id,
                UserName = owner.UserName ?? "",
                Email = owner.Email ?? ""
            })
            .ToListAsync(cancellationToken);

        var history = await (
            from change in _context.PrimaryOwnerChanges
                .AsNoTracking()
            join previousOwner in _context.Users
                on change.PreviousOwnerId equals previousOwner.Id
            join nextOwner in _context.Users
                on change.NewOwnerId equals nextOwner.Id
            join administrator in _context.Users
                on change.ChangedByUserId equals administrator.Id
            where change.AnimalId == animalId
            orderby change.ChangedAtUtc descending,
                    change.Id descending
            select new PrimaryOwnerChangeDto
            {
                Id = change.Id,
                AnimalId = change.AnimalId,
                PreviousOwnerUserName =
                    previousOwner.UserName ?? "",
                NewOwnerUserName =
                    nextOwner.UserName ?? "",
                ChangedByUserName =
                    administrator.UserName ?? "",
                ChangedAtUtc = change.ChangedAtUtc,
                Reason = change.Reason
            })
            .ToListAsync(cancellationToken);

        return new PrimaryOwnerManagementDto
        {
            AnimalId = animal.AnimalId,
            AnimalName = animal.AnimalName,
            Species = animal.Species,
            CurrentPrimaryOwnerId =
                animal.CurrentPrimaryOwnerId,
            CurrentPrimaryOwnerUserName =
                animal.CurrentPrimaryOwnerUserName,
            Candidates = candidates,
            History = history
        };
    }

    public async Task<PrimaryOwnerChangeResult> ChangeAsync(
        Guid animalId,
        ChangePrimaryOwnerDto dto,
        string actingAdminId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var validationResults = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            dto,
            new ValidationContext(dto),
            validationResults,
            validateAllProperties: true);

        if (!isValid)
        {
            return Failure(
                validationResults.FirstOrDefault()?.ErrorMessage
                ?? "Невалидни данни за промяната.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            if (!await IsActiveAdminAsync(actingAdminId))
            {
                return Failure(
                    "Само активен Admin може да сменя основния собственик.");
            }

            var ownerships = await _context.AnimalOwnerships
                .Where(link =>
                    link.AnimalId == animalId &&
                    link.IsActive)
                .OrderBy(link => link.Id)
                .ToListAsync(cancellationToken);

            var primaryOwnerships = ownerships
                .Where(link => link.IsPrimary)
                .ToList();

            if (primaryOwnerships.Count != 1)
            {
                return Failure(
                    "Животното трябва да има точно един активен " +
                    "основен собственик. Необходима е проверка на данните.");
            }

            var previousOwnership = primaryOwnerships[0];

            var newOwner = await _userManager.FindByIdAsync(
                dto.NewOwnerId);

            if (newOwner is null ||
                !newOwner.IsActive ||
                !await _userManager.IsInRoleAsync(
                    newOwner, "Owner"))
            {
                return Failure(
                    "Новият основен собственик трябва да е активен Owner.");
            }

            if (previousOwnership.OwnerId == newOwner.Id)
            {
                return Failure(
                    "Избраният потребител вече е основният собственик.");
            }

            var nextOwnership = ownerships.FirstOrDefault(
                link =>
                    link.OwnerId == newOwner.Id &&
                    !link.IsPrimary);

            if (nextOwnership is null)
            {
                return Failure(
                    "Новият основен собственик трябва първо да е " +
                    "потвърден активен съсобственик на животното.");
            }

            var historyEntry = new PrimaryOwnerChange(
                animalId,
                previousOwnership.OwnerId,
                nextOwnership.OwnerId,
                actingAdminId,
                dto.Reason);

            previousOwnership.DemoteToCoOwner();

            await _context.SaveChangesAsync(
                cancellationToken);

            nextOwnership.PromoteToPrimary();

            _context.PrimaryOwnerChanges.Add(historyEntry);

            await _context.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return new PrimaryOwnerChangeResult
            {
                Succeeded = true,
                ChangeId = historyEntry.Id
            };
        }
        catch (DbUpdateException exception)
        {
            _logger.LogWarning(
                exception,
                "Primary owner change could not be saved.");

            return Failure(
                "Промяната не беше записана. " +
                "Обнови страницата и опитай отново.");
        }
    }

    private async Task<bool> IsActiveAdminAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        var user = await _userManager.FindByIdAsync(userId);

        return user is not null &&
               user.IsActive &&
               await _userManager.IsInRoleAsync(user, "Admin");
    }

    private IQueryable<ApplicationUser> GetActiveOwnersQuery()
    {
        return
            from user in _context.Users.AsNoTracking()
            join userRole in _context.UserRoles
                on user.Id equals userRole.UserId
            join role in _context.Roles
                on userRole.RoleId equals role.Id
            where user.IsActive &&
                  role.NormalizedName == "OWNER"
            select user;
    }

    private IQueryable<PrimaryOwnerManagementDto> GetAnimalsQuery()
    {
        return _context.Animals
            .AsNoTracking()
            .Select(animal => new PrimaryOwnerManagementDto
            {
                AnimalId = animal.Id,
                AnimalName = animal.Name,
                Species = animal.Species,

                CurrentPrimaryOwnerId =
                    _context.AnimalOwnerships
                        .Where(link =>
                            link.AnimalId == animal.Id &&
                            link.IsActive &&
                            link.IsPrimary)
                        .Select(link => link.OwnerId)
                        .FirstOrDefault(),

                CurrentPrimaryOwnerUserName =
                    (from link in _context.AnimalOwnerships
                     join owner in _context.Users
                         on link.OwnerId equals owner.Id
                     where link.AnimalId == animal.Id &&
                           link.IsActive &&
                           link.IsPrimary
                     select owner.UserName)
                    .FirstOrDefault()
            });
    }

    private static PrimaryOwnerChangeResult Failure(string error)
    {
        return new PrimaryOwnerChangeResult
        {
            Succeeded = false,
            Error = error
        };
    }
}