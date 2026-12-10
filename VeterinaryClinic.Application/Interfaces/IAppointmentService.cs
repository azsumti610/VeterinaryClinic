using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Application.Interfaces
{
    public interface IAppointmentService
    {
        Task<IReadOnlyList<BookableAnimalDto>> GetBookableAnimalsAsync(
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AppointmentDto>> GetListAsync(
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<AppointmentDto?> GetDetailsAsync(
            Guid appointmentId,
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<AppointmentOperationResult> CreateAsync(
            CreateAppointmentDto dto,
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<AppointmentOperationResult> ApproveAsync(
            Guid appointmentId,
            string reason,
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<AppointmentOperationResult> RejectAsync(
            Guid appointmentId,
            string reason,
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<AppointmentOperationResult> CancelAsync(
            Guid appointmentId,
            string reason,
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<AppointmentOperationResult> DeleteAsync(
    Guid appointmentId,
    string actingUserId,
    CancellationToken cancellationToken = default);
        Task<AppointmentOperationResult> RescheduleAsync(
            Guid appointmentId,
            RescheduleAppointmentDto dto,
            string actingUserId,
            CancellationToken cancellationToken = default);
    }
}
