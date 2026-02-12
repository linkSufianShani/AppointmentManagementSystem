// AppointmentManagementSystem.Core/Interfaces/ITrainingCenterService.cs
using AppointmentManagementSystem.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{
    public interface ITrainingCenterService
    {
        Task<ApiResponse<TrainingCenterDto>> CreateCenterAsync(TrainingCenterDto request, Guid adminId);
        Task<ApiResponse<TrainingCenterDto>> UpdateCenterAsync(Guid centerId, TrainingCenterDto request);
        Task<ApiResponse<bool>> ApproveCenterAsync(Guid centerId, Guid ministryId);
        Task<ApiResponse<bool>> DisableCenterAsync(Guid centerId, Guid ministryId, string reason);
        Task<ApiResponse<IEnumerable<TrainingCenterDto>>> GetCentersByCityAsync(string city);
        Task<ApiResponse<IEnumerable<TrainingCenterDto>>> GetAllCentersAsync();
        Task<ApiResponse<CenterDashboardDto>> GetCenterDashboardAsync(Guid centerId);
        Task<ApiResponse<bool>> UpdateCenterAllocationAsync(CenterAllocationRequest request);
        Task<ApiResponse<IEnumerable<CenterPerformanceDto>>> GetCenterPerformanceAsync(string city = null, int? month = null, int? year = null);
        Task<ApiResponse<TrainingCenterDto>> GetCenterByIdAsync(Guid centerId);
    }
}