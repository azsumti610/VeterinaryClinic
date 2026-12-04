using System;
using System.Collections.Generic;
using System.Text;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Application.Interfaces
{
    public interface IClinicServiceAdministrationService
    {
        Task<IReadOnlyList<ClinicServiceDto>> GetAllAsync(
            string adminUserId,
            CancellationToken cancellationToken = default);
        Task<ClinicServiceDto?> GetByIdAsync(
            Guid serviceId,
            string adminUserId,
            CancellationToken cancellationToken = default);
        Task<ClinicServiceOperationResult> CreateAsync(
            SaveClinicServiceDto dto,
            string adminUserId,
            CancellationToken cancellationToken = default);
        Task<ClinicServiceOperationResult> UpdateAsync(
            Guid serviceId,
            SaveClinicServiceDto dto,
            string adminUserId,
            CancellationToken cancellationToken = default);
        Task<ClinicServiceOperationResult> SetActiveAsync(
            Guid serviceId,
            bool isActive,
            string adminUserId,
            CancellationToken cancellationToken = default);
    }
}
