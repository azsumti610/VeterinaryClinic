using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Application.Interfaces;

public interface IVisitService
{
    Task<IReadOnlyList<BookableAnimalDto>> GetActiveAnimalsAsync(
    string actingUserId,
    CancellationToken cancellationToken = default);
    Task<IReadOnlyList<VisitDto>> GetListAsync(
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<VisitDto?> GetByIdAsync(
        Guid visitId,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<Guid?> GetVisitIdByAppointmentAsync(
        Guid appointmentId,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<VisitOperationResult> MarkAppointmentArrivedAsync(
        Guid appointmentId,
        string reason,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<VisitOperationResult> MarkAppointmentNoShowAsync(
        Guid appointmentId,
        string reason,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<VisitOperationResult> StartScheduledVisitAsync(
        Guid appointmentId,
        StartScheduledVisitDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<VisitOperationResult> StartEmergencyVisitAsync(
        StartEmergencyVisitDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<VisitOperationResult> CompleteVisitAsync(
        Guid visitId,
        string? summaryNotes,
        string actingUserId,
        CancellationToken cancellationToken = default);
}