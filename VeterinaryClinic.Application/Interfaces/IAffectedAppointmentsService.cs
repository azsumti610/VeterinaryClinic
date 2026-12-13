using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Application.Interfaces;

public interface IAffectedAppointmentsService
{
    Task<IReadOnlyList<AffectedAppointmentDto>> GetAffectedAsync(
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<AppointmentOperationResult> ApplyAlternativeAsync(
        Guid appointmentId,
        string newDoctorId,
        DateTime newStartsAtLocal,
        string reason,
        string actingUserId,
        CancellationToken cancellationToken = default);
}