using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Application.Interfaces;

public interface IMedicalExamService
{
    Task<MedicalExamDto?> GetByVisitIdAsync(
        Guid visitId,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MedicalExamDto>> GetByAnimalIdAsync(
        Guid animalId,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalExamOperationResult> SaveDraftAsync(
        Guid visitId,
        SaveMedicalExamDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalExamOperationResult> FinalizeAsync(
        Guid visitId,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalExamOperationResult> AmendAsync(
        Guid visitId,
        AmendMedicalExamDto dto,
        string actingUserId,
        CancellationToken cancellationToken = default);

    Task<MedicalExamOperationResult> SetPublishedAsync(
        Guid visitId,
        bool publish,
        string actingUserId,
        CancellationToken cancellationToken = default);
}