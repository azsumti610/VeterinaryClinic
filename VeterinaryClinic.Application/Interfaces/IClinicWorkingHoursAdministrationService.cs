using System;
using System.Collections.Generic;
using System.Text;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Application.Interfaces
{
    public interface IClinicWorkingHoursAdministrationService
    {
        Task<IReadOnlyList<ClinicWorkingHoursDto>> GetAllAsync(
            string adminUserId,
            CancellationToken cancellationToken = default);
        Task<ClinicWorkingHoursDto?> GetByIdAsync(
            Guid workingHoursId,
            string adminUserId,
            CancellationToken cancellationToken = default);
        Task<ClinicWorkingHoursOperationResult> CreateAsync(
            SaveClinicWorkingHoursDto dto,
            string adminUserId,
            CancellationToken cancellationToken = default);
        Task<ClinicWorkingHoursOperationResult> UpdateAsync(
            Guid workingHoursId,
            SaveClinicWorkingHoursDto dto,
            string adminUserId,
            CancellationToken cancellationToken = default);
        Task<ClinicWorkingHoursOperationResult> SetActiveAsync(
            Guid workingHoursId,
            bool isActive,
            string adminUserId,
            CancellationToken cancellationToken = default);
    }
}
