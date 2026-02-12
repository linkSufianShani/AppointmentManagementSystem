// AppointmentManagementSystem.Web/Services/WebDashboardService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;
using AppointmentManagementSystem.Web.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Web.Services
{
    public class WebDashboardService : IDashboardService
    {
        private readonly IApiClientService _apiClient;

        public WebDashboardService(IApiClientService apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<ApiResponse<object>> GetStatisticsAsync(int roleId, Guid? userId = null)
        {
            var endpoint = userId.HasValue
                ? $"/api/dashboard/statistics/{roleId}/{userId}"
                : $"/api/dashboard/statistics/{roleId}";

            return await _apiClient.GetAsync<object>(endpoint);
        }

        public async Task<ApiResponse<List<ActivityDto>>> GetRecentActivitiesAsync(int roleId, Guid? userId = null, int count = 5)
        {
            var endpoint = userId.HasValue
                ? $"/api/dashboard/activities/{roleId}/{userId}?count={count}"
                : $"/api/dashboard/activities/{roleId}?count={count}";

            return await _apiClient.GetAsync<List<ActivityDto>>(endpoint);
        }

        // Additional methods from your Core DashboardService
        public async Task<ApiResponse<MinistryDashboardDto>> GetMinistryDashboardAsync(string city = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var endpoint = "/api/dashboard/ministry";
            var query = new List<string>();

            if (!string.IsNullOrEmpty(city))
                query.Add($"city={Uri.EscapeDataString(city)}");
            if (fromDate.HasValue)
                query.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
            if (toDate.HasValue)
                query.Add($"toDate={toDate.Value:yyyy-MM-dd}");

            if (query.Count > 0)
                endpoint += "?" + string.Join("&", query);

            return await _apiClient.GetAsync<MinistryDashboardDto>(endpoint);
        }

        public async Task<ApiResponse<SuperAdminDashboardDto>> GetSuperAdminDashboardAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var endpoint = "/api/dashboard/superadmin";
            var query = new List<string>();

            if (fromDate.HasValue)
                query.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
            if (toDate.HasValue)
                query.Add($"toDate={toDate.Value:yyyy-MM-dd}");

            if (query.Count > 0)
                endpoint += "?" + string.Join("&", query);

            return await _apiClient.GetAsync<SuperAdminDashboardDto>(endpoint);
        }

        public async Task<ApiResponse<CenterDashboardDto>> GetCenterDashboardAsync(Guid centerId, DateTime date)
        {
            return await _apiClient.GetAsync<CenterDashboardDto>($"/api/dashboard/center/{centerId}/{date:yyyy-MM-dd}");
        }

        public async Task<ApiResponse<OEPDashboardDto>> GetOEPDashboardAsync(Guid oepId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var endpoint = $"/api/dashboard/oep/{oepId}";
            var query = new List<string>();

            if (fromDate.HasValue)
                query.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
            if (toDate.HasValue)
                query.Add($"toDate={toDate.Value:yyyy-MM-dd}");

            if (query.Count > 0)
                endpoint += "?" + string.Join("&", query);

            return await _apiClient.GetAsync<OEPDashboardDto>(endpoint);
        }

        public async Task<ApiResponse<IEnumerable<object>>> GetChartsDataAsync(string chartType, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var endpoint = $"/api/dashboard/charts/{chartType}";
            var query = new List<string>();

            if (fromDate.HasValue)
                query.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
            if (toDate.HasValue)
                query.Add($"toDate={toDate.Value:yyyy-MM-dd}");

            if (query.Count > 0)
                endpoint += "?" + string.Join("&", query);

            return await _apiClient.GetAsync<IEnumerable<object>>(endpoint);
        }

        public Task<ApiResponse<object>> GetStatisticsAsync(int roleId, Guid userId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            throw new NotImplementedException();
        }

        public Task<ApiResponse<IEnumerable<AppointmentDto>>> GetRecentActivitiesAsync(int roleId, Guid userId, int count = 10)
        {
            throw new NotImplementedException();
        }
    }
}