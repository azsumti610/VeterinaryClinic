using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Application.Interfaces
{
    public interface IDoctorAbsenceService
    {
        Task<IReadOnlyList<DoctorScheduleUserDto>> GetDoctorsAsync(
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<IReadOnlyList<DoctorAbsenceDto>> GetAllAsync(
            string doctorId,
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<DoctorAbsenceDto?> GetByIdAsync(
            Guid absenceId,
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<DoctorAbsenceOperationResult> CreateAsync(
            string doctorId,
            SaveDoctorAbsenceDto dto,
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<DoctorAbsenceOperationResult> UpdateAsync(
            Guid absenceId,
            SaveDoctorAbsenceDto dto,
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<DoctorAbsenceOperationResult> SetActiveAsync(
            Guid absenceId,
            bool isActive,
            string actingUserId,
            CancellationToken cancellationToken = default);
    }
}
