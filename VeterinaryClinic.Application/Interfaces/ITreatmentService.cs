using System;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Domain.Entities;

namespace VeterinaryClinic.Application.Interfaces;

public interface ITreatmentService
{
    Task<VisitTreatmentDto?> GetForVisitAsync(
        Guid visitId,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalOperationResult> AddPrescriptionAsync(
        Guid visitId,
        CreatePrescriptionDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalOperationResult> UpdatePrescriptionStatusAsync(
        Guid prescriptionId,
        PrescriptionStatus status,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalOperationResult> SetPrescriptionPublishedAsync(
        Guid prescriptionId,
        bool publish,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalOperationResult> RecordAdministrationAsync(
        Guid visitId,
        CreateTreatmentAdministrationDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalOperationResult> SetAdministrationPublishedAsync(
        Guid administrationId,
        bool publish,
        string actingUserId,
        CancellationToken cancellationToken = default);
}