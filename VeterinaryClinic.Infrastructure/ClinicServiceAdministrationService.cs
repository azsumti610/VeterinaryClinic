using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Application.Interfaces;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Data;

namespace VeterinaryClinic.Infrastructure;

public sealed class ClinicServiceAdministrationService
    : IClinicServiceAdministrationService
{
    private readonly ApplicationDbContext _dbContext;

    public ClinicServiceAdministrationService(
        ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ClinicServiceDto>> GetAllAsync(
        string adminUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsActiveAdminAsync(
            adminUserId,
            cancellationToken))
        {
            return Array.Empty<ClinicServiceDto>();
        }

        return await _dbContext.ClinicServices
            .AsNoTracking()
            .OrderBy(service => service.Name)
            .ThenBy(service => service.Id)
            .Select(service => new ClinicServiceDto
            {
                Id = service.Id,
                Name = service.Name,
                Type = service.Type,
                DurationMinutes = service.DurationMinutes,
                BufferMinutes = service.BufferMinutes,
                IsActive = service.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ClinicServiceDto?> GetByIdAsync(
        Guid serviceId,
        string adminUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsActiveAdminAsync(
            adminUserId,
            cancellationToken))
        {
            return null;
        }

        return await _dbContext.ClinicServices
            .AsNoTracking()
            .Where(service => service.Id == serviceId)
            .Select(service => new ClinicServiceDto
            {
                Id = service.Id,
                Name = service.Name,
                Type = service.Type,
                DurationMinutes = service.DurationMinutes,
                BufferMinutes = service.BufferMinutes,
                IsActive = service.IsActive
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<ClinicServiceOperationResult> CreateAsync(
        SaveClinicServiceDto dto,
        string adminUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsActiveAdminAsync(
            adminUserId,
            cancellationToken))
        {
            return Failure(
                "Само активен администратор може да управлява услугите.");
        }

        var validationError = ValidateDto(dto);

        if (validationError is not null)
        {
            return Failure(validationError);
        }

        var service = new ClinicService(
            name: dto.Name,
            durationMinutes: dto.DurationMinutes,
            bufferMinutes: dto.BufferMinutes,
            type: dto.Type);

        _dbContext.ClinicServices.Add(service);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Success(service.Id);
    }

    public async Task<ClinicServiceOperationResult> UpdateAsync(
        Guid serviceId,
        SaveClinicServiceDto dto,
        string adminUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsActiveAdminAsync(
            adminUserId,
            cancellationToken))
        {
            return Failure(
                "Само активен администратор може да управлява услугите.");
        }

        var validationError = ValidateDto(dto);

        if (validationError is not null)
        {
            return Failure(validationError);
        }

        var service = await _dbContext.ClinicServices
            .SingleOrDefaultAsync(
                service => service.Id == serviceId,
                cancellationToken);

        if (service is null)
        {
            return Failure("Услугата не е намерена.");
        }

        service.UpdateDetails(
            name: dto.Name,
            durationMinutes: dto.DurationMinutes,
            bufferMinutes: dto.BufferMinutes,
            type: dto.Type);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Success(service.Id);
    }

    public async Task<ClinicServiceOperationResult> SetActiveAsync(
        Guid serviceId,
        bool isActive,
        string adminUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsActiveAdminAsync(
            adminUserId,
            cancellationToken))
        {
            return Failure(
                "Само активен администратор може да управлява услугите.");
        }

        var service = await _dbContext.ClinicServices
            .SingleOrDefaultAsync(
                service => service.Id == serviceId,
                cancellationToken);

        if (service is null)
        {
            return Failure("Услугата не е намерена.");
        }

        service.SetActive(isActive);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Success(service.Id);
    }

    private async Task<bool> IsActiveAdminAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        return await (
            from user in _dbContext.Users
            join userRole in _dbContext.UserRoles
                on user.Id equals userRole.UserId
            join role in _dbContext.Roles
                on userRole.RoleId equals role.Id
            where user.Id == userId
                  && user.IsActive
                  && role.NormalizedName == "ADMIN"
            select user.Id)
            .AnyAsync(cancellationToken);
    }

    private static string? ValidateDto(
        SaveClinicServiceDto? dto)
    {
        if (dto is null)
        {
            return "Не са подадени данни за услугата.";
        }

        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            dto,
            new ValidationContext(dto),
            results,
            validateAllProperties: true);

        if (isValid)
        {
            return null;
        }

        return results.FirstOrDefault()?.ErrorMessage
            ?? "Невалидни данни за услугата.";
    }

    private static ClinicServiceOperationResult Success(
        Guid serviceId)
    {
        return new ClinicServiceOperationResult
        {
            Succeeded = true,
            ServiceId = serviceId
        };
    }

    private static ClinicServiceOperationResult Failure(
        string error)
    {
        return new ClinicServiceOperationResult
        {
            Succeeded = false,
            Error = error
        };
    }
}