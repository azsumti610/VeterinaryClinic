using System;
using System.Collections.Generic;
using System.Text;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Application.Interfaces
{
    public interface IPrimaryOwnershipService
    {
        Task<IReadOnlyList<PrimaryOwnerManagementDto>> SearchAsync(
       string actingAdminId,
       string? search = null,
       CancellationToken cancellationToken = default);
        Task<PrimaryOwnerManagementDto?> GetDetailsAsync(
            Guid animalId,
            string actingAdminId,
            CancellationToken cancellationToken = default);
        Task<PrimaryOwnerChangeResult> ChangeAsync(
            Guid animalId,
            ChangePrimaryOwnerDto dto,
            string actingAdminId,
            CancellationToken cancellationToken = default);
    }
}
