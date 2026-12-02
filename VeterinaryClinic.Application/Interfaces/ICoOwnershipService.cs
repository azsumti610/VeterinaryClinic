using System;
using System.Collections.Generic;
using System.Text;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Application.Interfaces
{
    public interface ICoOwnershipService
    {
        Task<CoOwnershipOperationResult> CreateAsync(
        Guid animalId,
        CreateCoOwnershipRequestDto dto,
        string requestedByUserId,
        CancellationToken cancellationToken = default);
        Task<IReadOnlyList<CoOwnershipRequestDto>> GetMyRequestsAsync(
            string requestedByUserId,
            CancellationToken cancellationToken = default);
        Task<IReadOnlyList<CoOwnershipRequestDto>> GetPendingAsync(
            string actingAdminId,
            CancellationToken cancellationToken = default);
        Task<CoOwnershipOperationResult> ApproveAsync(
            Guid requestId,
            string actingAdminId,
            CancellationToken cancellationToken = default);
        Task<CoOwnershipOperationResult> RejectAsync(
            Guid requestId,
            string reason,
            string actingAdminId,
            CancellationToken cancellationToken = default);
        Task<bool> CanRequestAsync(
            Guid animalId,
            string userId,
            CancellationToken cancellationToken = default);
    }
}
