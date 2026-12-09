using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Application.Interfaces
{
    public interface IAvailabilityService
    {
        Task<IReadOnlyList<ClinicServiceDto>> GetServicesAsync(
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<IReadOnlyList<DoctorScheduleUserDto>> GetDoctorsAsync(
            string actingUserId,
            CancellationToken cancellationToken = default);
        Task<AvailableSlotsResult> FindAsync(
            FindAvailableSlotsDto dto,
            string actingUserId,
            CancellationToken cancellationToken = default);
    }
}
