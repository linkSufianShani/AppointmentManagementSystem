// AppointmentManagementSystem.Core/Interfaces/IDashboardService.cs
using AppointmentManagementSystem.Core.DTOs;
using System;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{
    public interface IDashboardService
    {
        Task<ApiResponse<MinistryDashboardDto>> GetMinistryDashboardAsync(string city = null, DateTime? fromDate = null, DateTime? toDate = null);
        Task<ApiResponse<SuperAdminDashboardDto>> GetSuperAdminDashboardAsync(DateTime? fromDate = null, DateTime? toDate = null);
        Task<ApiResponse<CenterDashboardDto>> GetCenterDashboardAsync(Guid centerId, DateTime date);
        Task<ApiResponse<OEPDashboardDto>> GetOEPDashboardAsync(Guid oepId, DateTime? fromDate = null, DateTime? toDate = null);
        Task<ApiResponse<object>> GetStatisticsAsync(int roleId, Guid userId, DateTime? fromDate = null, DateTime? toDate = null);
        Task<ApiResponse<IEnumerable<AppointmentDto>>> GetRecentActivitiesAsync(int roleId, Guid userId, int count = 10);
        Task<ApiResponse<IEnumerable<object>>> GetChartsDataAsync(string chartType, DateTime? fromDate = null, DateTime? toDate = null);
    }
}