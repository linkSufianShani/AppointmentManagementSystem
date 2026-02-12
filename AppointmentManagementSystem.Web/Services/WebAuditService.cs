// AppointmentManagementSystem.Web/Services/WebAuditService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;

namespace AppointmentManagementSystem.Web.Services
{
    public class WebAuditService : IAuditService
    {
        private readonly IApiClientService _apiClient;

        public WebAuditService(IApiClientService apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task LogActionAsync(Guid? userId, string action, string entityType, Guid? entityId, string oldValues = null, string newValues = null, string ipAddress = null, string userAgent = null)
        {
            await _apiClient.PostAsync<object>("/api/audit", new
            {
                userId,
                action,
                entityType,
                entityId,
                oldValues,
                newValues,
                ipAddress,
                userAgent,
                timestamp = DateTime.UtcNow
            });
        }

        public async Task<IEnumerable<AuditLogDto>> GetAuditLogsAsync(DateTime? fromDate = null, DateTime? toDate = null, Guid? userId = null, string action = null)
        {
            var query = "/api/audit?";
            if (fromDate.HasValue) query += $"fromDate={fromDate.Value:yyyy-MM-dd}&";
            if (toDate.HasValue) query += $"toDate={toDate.Value:yyyy-MM-dd}&";
            if (userId.HasValue) query += $"userId={userId}&";
            if (!string.IsNullOrEmpty(action)) query += $"action={action}";

            var response = await _apiClient.GetAsync<List<AuditLogDto>>(query);
            return response.Data ?? new List<AuditLogDto>();
        }

        public async Task<IEnumerable<AuditLogDto>> GetEntityAuditLogsAsync(string entityType, Guid entityId)
        {
            var response = await _apiClient.GetAsync<List<AuditLogDto>>($"/api/audit/entity/{entityType}/{entityId}");
            return response.Data ?? new List<AuditLogDto>();
        }

        public async Task ClearOldLogsAsync(int daysToKeep)
        {
            await _apiClient.DeleteAsync<object>($"/api/audit/clear-old?daysToKeep={daysToKeep}");
        }
    }
}