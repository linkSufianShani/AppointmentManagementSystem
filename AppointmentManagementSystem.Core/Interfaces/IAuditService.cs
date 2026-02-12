// AppointmentManagementSystem.Core/Interfaces/IAuditService.cs
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{
    public interface IAuditService
    {
        Task LogActionAsync(Guid? userId, string action, string entityType, Guid? entityId, string oldValues = null, string newValues = null, string ipAddress = null, string userAgent = null);
        Task<IEnumerable<AuditLogDto>> GetAuditLogsAsync(DateTime? fromDate = null, DateTime? toDate = null, Guid? userId = null, string action = null);
        Task<IEnumerable<AuditLogDto>> GetEntityAuditLogsAsync(string entityType, Guid entityId);
        Task ClearOldLogsAsync(int daysToKeep);
    }

    public class AuditLogDto
    {
        public DateTime Timestamp { get; set; }
        public string UserName { get; set; }
        public string Action { get; set; }
        public string EntityType { get; set; }
        public string EntityId { get; set; }
        public string OldValues { get; set; }
        public string NewValues { get; set; }
        public string IPAddress { get; set; }
        public string UserAgent { get; set; }
    }
}