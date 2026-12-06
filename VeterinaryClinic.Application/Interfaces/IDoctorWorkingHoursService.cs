using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Application.Interfaces
{
    public interface IDoctorWorkingHoursService
    {
        Task<IReadOnlyList<DoctorScheduleUserDto>> GetDoctorsAsync(
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<IReadOnlyList<DoctorWorkingHoursDto>> GetAllAsync(
            string doctorId,
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<DoctorWorkingHoursDto?> GetByIdAsync(
            Guid workingHoursId,
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<DoctorWorkingHoursOperationResult> CreateAsync(
            string doctorId,
            SaveDoctorWorkingHoursDto dto,
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<DoctorWorkingHoursOperationResult> UpdateAsync(
            Guid workingHoursId,
            SaveDoctorWorkingHoursDto dto,
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<DoctorWorkingHoursOperationResult> SetActiveAsync(
            Guid workingHoursId,
            bool isActive,
            string actingUserId,
            CancellationToken cancellationToken = default);
    }
}
