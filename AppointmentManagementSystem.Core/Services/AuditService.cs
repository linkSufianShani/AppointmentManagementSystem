// AppointmentManagementSystem.Core/Services/AuditService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Services
{
    public class AuditService : IAuditService
    {
        private readonly IUnitOfWork _unitOfWork;

        public AuditService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task LogActionAsync(Guid? userId, string action, string entityType, Guid? entityId, string oldValues = null, string newValues = null, string ipAddress = null, string userAgent = null)
        {
            try
            {
                var auditLog = new AuditLog
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    Action = action,
                    EntityType = entityType,
                    EntityId = entityId,
                    OldValues = oldValues,
                    NewValues = newValues,
                    IPAddress = ipAddress,
                    UserAgent = userAgent,
                    Timestamp = DateTime.UtcNow
                };

                await _unitOfWork.AuditLogs.AddAsync(auditLog);
                await _unitOfWork.CompleteAsync();
            }
            catch (Exception)
            {
                // Don't throw if audit logging fails - it shouldn't break the main functionality
            }
        }

        public async Task<IEnumerable<AuditLogDto>> GetAuditLogsAsync(DateTime? fromDate = null, DateTime? toDate = null, Guid? userId = null, string action = null)
        {
            try
            {
                var query = await _unitOfWork.AuditLogs.GetLogsByDateRangeAsync(
                    fromDate ?? DateTime.UtcNow.AddDays(-30),
                    toDate ?? DateTime.UtcNow);

                if (userId.HasValue)
                    query = query.Where(log => log.UserId == userId.Value);

                if (!string.IsNullOrEmpty(action))
                    query = query.Where(log => log.Action.Contains(action, StringComparison.OrdinalIgnoreCase));

                var auditLogs = query
                    .Select(log => new AuditLogDto
                    {
                        Timestamp = log.Timestamp,
                        UserName = log.User?.FullName ?? "System",
                        Action = log.Action,
                        EntityType = log.EntityType,
                        EntityId = log.EntityId?.ToString(),
                        OldValues = log.OldValues,
                        NewValues = log.NewValues,
                        IPAddress = log.IPAddress,
                        UserAgent = log.UserAgent
                    })
                    .OrderByDescending(log => log.Timestamp)
                    .ToList();

                return auditLogs;
            }
            catch (Exception)
            {
                return new List<AuditLogDto>();
            }
        }

        public async Task<IEnumerable<AuditLogDto>> GetEntityAuditLogsAsync(string entityType, Guid entityId)
        {
            try
            {
                var logs = await _unitOfWork.AuditLogs.GetEntityLogsAsync(entityType, entityId);

                return logs.Select(log => new AuditLogDto
                {
                    Timestamp = log.Timestamp,
                    UserName = log.User?.FullName ?? "System",
                    Action = log.Action,
                    EntityType = log.EntityType,
                    EntityId = log.EntityId?.ToString(),
                    OldValues = log.OldValues,
                    NewValues = log.NewValues,
                    IPAddress = log.IPAddress,
                    UserAgent = log.UserAgent
                })
                .OrderByDescending(log => log.Timestamp)
                .ToList();
            }
            catch (Exception)
            {
                return new List<AuditLogDto>();
            }
        }

        public async Task ClearOldLogsAsync(int daysToKeep)
        {
            try
            {
                await _unitOfWork.AuditLogs.ClearOldLogsAsync(daysToKeep);
            }
            catch (Exception)
            {
                // Log error but don't throw
            }
        }
    }
}