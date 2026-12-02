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

public sealed class CoOwnershipService : ICoOwnershipService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<CoOwnershipService> _logger;

    public CoOwnershipService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        ILogger<CoOwnershipService> logger)
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
    }
    public async Task<bool> CanRequestAsync(
    Guid animalId,
    string userId,
    CancellationToken cancellationToken = default)
    {
        if (!await IsActiveInRoleAsync(userId, "Owner"))
        {
            return false;
        }

        return await _context.AnimalOwnerships.AnyAsync(
            link =>
                link.AnimalId == animalId &&
                link.OwnerId == userId &&
                link.IsActive &&
                link.IsPrimary,
            cancellationToken);
    }

    public Task<CoOwnershipOperationResult> CreateAsync(
        Guid animalId,
        CreateCoOwnershipRequestDto dto,
        string requestedByUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        Validator.ValidateObject(
            dto,
            new ValidationContext(dto),
            validateAllProperties: true);

        return ExecuteWriteAsync(async () =>
        {
            if (!await IsActiveInRoleAsync(
                    requestedByUserId, "Owner"))
            {
                return Failure(
                    "Нямаш право да подаваш заявка.");
            }

            var isPrimaryOwner =
                await _context.AnimalOwnerships.AnyAsync(
                    link =>
                        link.AnimalId == animalId &&
                        link.OwnerId == requestedByUserId &&
                        link.IsActive &&
                        link.IsPrimary,
                    cancellationToken);

            if (!isPrimaryOwner)
            {
                return Failure(
                    "Само основният собственик може да подаде заявката.");
            }

            var proposedOwner =
                await _userManager.FindByEmailAsync(
                    dto.ProposedOwnerEmail.Trim());

            if (proposedOwner is null ||
                !proposedOwner.IsActive ||
                !await _userManager.IsInRoleAsync(
                    proposedOwner, "Owner"))
            {
                return Failure(
                    "Посочи имейл на активен регистриран Owner.");
            }

            if (proposedOwner.Id == requestedByUserId)
            {
                return Failure(
                    "Не можеш да предложиш себе си за съсобственик.");
            }

            var alreadyOwner =
                await _context.AnimalOwnerships.AnyAsync(
                    link =>
                        link.AnimalId == animalId &&
                        link.OwnerId == proposedOwner.Id &&
                        link.IsActive,
                    cancellationToken);

            if (alreadyOwner)
            {
                return Failure(
                    "Потребителят вече е собственик на това животно.");
            }

            var hasPendingRequest =
                await _context.CoOwnershipRequests.AnyAsync(
                    pending =>
                        pending.AnimalId == animalId &&
                        pending.ProposedOwnerId == proposedOwner.Id &&
                        pending.Status ==
                            CoOwnershipRequestStatus.Pending,
                    cancellationToken);

            if (hasPendingRequest)
            {
                return Failure(
                    "Вече има чакаща заявка за този съсобственик.");
            }

            var newRequest = new CoOwnershipRequest(
                animalId,
                requestedByUserId,
                proposedOwner.Id);

            _context.CoOwnershipRequests.Add(newRequest);

            return Success(newRequest.Id);
        }, cancellationToken);
    }

    public async Task<IReadOnlyList<CoOwnershipRequestDto>>
        GetMyRequestsAsync(
            string requestedByUserId,
            CancellationToken cancellationToken = default)
    {
        if (!await IsActiveInRoleAsync(
                requestedByUserId, "Owner"))
        {
            return Array.Empty<CoOwnershipRequestDto>();
        }

        var requests = _context.CoOwnershipRequests
            .AsNoTracking()
            .Where(item =>
                item.RequestedByUserId == requestedByUserId);

        return await ToDtoQuery(requests)
            .OrderByDescending(item => item.RequestedAtUtc)
            .ThenByDescending(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CoOwnershipRequestDto>>
        GetPendingAsync(
            string actingAdminId,
            CancellationToken cancellationToken = default)
    {
        if (!await IsActiveInRoleAsync(
                actingAdminId, "Admin"))
        {
            return Array.Empty<CoOwnershipRequestDto>();
        }

        var requests = _context.CoOwnershipRequests
            .AsNoTracking()
            .Where(item =>
                item.Status == CoOwnershipRequestStatus.Pending);

        return await ToDtoQuery(requests)
            .OrderBy(item => item.RequestedAtUtc)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<CoOwnershipOperationResult> ApproveAsync(
        Guid requestId,
        string actingAdminId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteWriteAsync(async () =>
        {
            if (!await IsActiveInRoleAsync(
                    actingAdminId, "Admin"))
            {
                return Failure(
                    "Само активен Admin може да одобрява заявки.");
            }

            var request =
                await _context.CoOwnershipRequests
                    .FirstOrDefaultAsync(
                        item => item.Id == requestId,
                        cancellationToken);

            if (request is null)
            {
                return Failure(
                    "Заявката не е намерена.");
            }

            if (request.Status !=
                CoOwnershipRequestStatus.Pending)
            {
                return Failure(
                    "Заявката вече е разгледана.");
            }

            var requesterIsActiveOwner =
                await IsActiveInRoleAsync(
                    request.RequestedByUserId,
                    "Owner");

            var requesterIsStillPrimary =
                await _context.AnimalOwnerships.AnyAsync(
                    link =>
                        link.AnimalId == request.AnimalId &&
                        link.OwnerId == request.RequestedByUserId &&
                        link.IsActive &&
                        link.IsPrimary,
                    cancellationToken);

            if (!requesterIsActiveOwner ||
                !requesterIsStillPrimary)
            {
                return Failure(
                    "Заявителят вече не е активният основен собственик. " +
                    "Заявката може да бъде отказана с причина.");
            }

            if (!await IsActiveInRoleAsync(
                    request.ProposedOwnerId,
                    "Owner"))
            {
                return Failure(
                    "Предложеният съсобственик вече не е активен Owner.");
            }

            var existingOwnership =
                await _context.AnimalOwnerships
                    .FirstOrDefaultAsync(
                        link =>
                            link.AnimalId == request.AnimalId &&
                            link.OwnerId == request.ProposedOwnerId,
                        cancellationToken);

            if (existingOwnership is not null &&
                existingOwnership.IsActive)
            {
                return Failure(
                    "Потребителят вече има активна собственост. " +
                    "Заявката може да бъде отказана с причина.");
            }

            if (existingOwnership is null)
            {
                var newOwnership = new AnimalOwnership(
                    request.AnimalId,
                    request.ProposedOwnerId,
                    isPrimary: false,
                    confirmedByUserId: actingAdminId);

                _context.AnimalOwnerships.Add(newOwnership);
            }
            else
            {
                existingOwnership.ReactivateAsCoOwner(
                    actingAdminId);
            }

            request.Approve(actingAdminId);

            return Success(request.Id);
        }, cancellationToken);
    }

    public Task<CoOwnershipOperationResult> RejectAsync(
        Guid requestId,
        string reason,
        string actingAdminId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteWriteAsync(async () =>
        {
            if (!await IsActiveInRoleAsync(
                    actingAdminId, "Admin"))
            {
                return Failure(
                    "Само активен Admin може да отказва заявки.");
            }

            if (string.IsNullOrWhiteSpace(reason) ||
                reason.Length > 1000)
            {
                return Failure(
                    "Въведи причина за отказ до 1000 символа.");
            }

            var request =
                await _context.CoOwnershipRequests
                    .FirstOrDefaultAsync(
                        item => item.Id == requestId,
                        cancellationToken);

            if (request is null)
            {
                return Failure(
                    "Заявката не е намерена.");
            }

            if (request.Status !=
                CoOwnershipRequestStatus.Pending)
            {
                return Failure(
                    "Заявката вече е разгледана.");
            }

            request.Reject(
                actingAdminId,
                reason);

            return Success(request.Id);
        }, cancellationToken);
    }

    private async Task<bool> IsActiveInRoleAsync(
        string userId,
        string role)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        var user = await _userManager.FindByIdAsync(userId);

        return user is not null &&
               user.IsActive &&
               await _userManager.IsInRoleAsync(user, role);
    }

    private IQueryable<CoOwnershipRequestDto> ToDtoQuery(
        IQueryable<CoOwnershipRequest> requests)
    {
        return
            from request in requests
            join animal in _context.Animals
                on request.AnimalId equals animal.Id
            join requester in _context.Users
                on request.RequestedByUserId equals requester.Id
            join proposedOwner in _context.Users
                on request.ProposedOwnerId equals proposedOwner.Id
            join reviewer in _context.Users
                on request.ReviewedByUserId equals reviewer.Id
                into reviewers
            from reviewer in reviewers.DefaultIfEmpty()
            select new CoOwnershipRequestDto
            {
                Id = request.Id,
                AnimalId = request.AnimalId,
                AnimalName = animal.Name,
                RequestedByUserName =
                    requester.UserName ?? "",
                ProposedOwnerEmail =
                    proposedOwner.Email ?? "",
                RequestedAtUtc = request.RequestedAtUtc,
                Status = request.Status,
                ReviewedByUserName =
                    reviewer == null
                        ? null
                        : reviewer.UserName,
                ReviewedAtUtc = request.ReviewedAtUtc,
                ReviewReason = request.ReviewReason
            };
    }

    private async Task<CoOwnershipOperationResult> ExecuteWriteAsync(
        Func<Task<CoOwnershipOperationResult>> operation,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var result = await operation();

            if (!result.Succeeded)
            {
                return result;
            }

            await _context.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return result;
        }
        catch (DbUpdateException exception)
        {
            _logger.LogWarning(
                exception,
                "Co-ownership database write failed.");

            return Failure(
                "Промяната не беше записана. " +
                "Обнови страницата и опитай отново.");
        }
    }

    private static CoOwnershipOperationResult Success(
        Guid requestId)
    {
        return new CoOwnershipOperationResult
        {
            Succeeded = true,
            RequestId = requestId
        };
    }

    private static CoOwnershipOperationResult Failure(
        string error)
    {
        return new CoOwnershipOperationResult
        {
            Succeeded = false,
            Error = error
        };
    }
}