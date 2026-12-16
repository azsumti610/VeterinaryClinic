using System;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;
using VeterinaryClinic.Domain.Entities;

namespace VeterinaryClinic.Application.Interfaces;

public interface IDiagnosisAndCaseService
{
    Task<VisitDiagnosesAndCasesDto?> GetForVisitAsync(
        Guid visitId,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalOperationResult> AddDiagnosisAsync(
        Guid visitId,
        CreateDiagnosisDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalOperationResult> UpdateDiagnosisTypeAsync(
        Guid diagnosisId,
        DiagnosisType newType,
        string? notes,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalOperationResult> SetDiagnosisPublishedAsync(
        Guid diagnosisId,
        bool publish,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalOperationResult> CreateCaseAsync(
        Guid visitId,
        CreateMedicalCaseDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalOperationResult> LinkVisitToCaseAsync(
        Guid visitId,
        Guid medicalCaseId,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalOperationResult> CloseCaseAsync(
        Guid medicalCaseId,
        string? closeNotes,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalOperationResult> ReopenCaseAsync(
        Guid medicalCaseId,
        string reason,
        string actingUserId,
        CancellationToken cancellationToken = default);
}