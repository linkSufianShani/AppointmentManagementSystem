// AppointmentManagementSystem.Infrastructure/Data/Repositories/AuditLogRepository.cs
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.Data.Repositories
{
    public class AuditLogRepository : Repository<AuditLog>, IAuditLogRepository
    {
        public AuditLogRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<AuditLog>> GetLogsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _context.AuditLogs
                .Include(al => al.User)
                .Where(al => al.Timestamp >= startDate && al.Timestamp <= endDate)
                .OrderByDescending(al => al.Timestamp)
                .ToListAsync();
        }

        public async Task<IEnumerable<AuditLog>> GetLogsByUserAsync(Guid userId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _context.AuditLogs
                .Include(al => al.User)
                .Where(al => al.UserId == userId);

            if (fromDate.HasValue)
                query = query.Where(al => al.Timestamp >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(al => al.Timestamp <= toDate.Value);

            return await query
                .OrderByDescending(al => al.Timestamp)
                .ToListAsync();
        }

        public async Task<IEnumerable<AuditLog>> GetLogsByActionAsync(string action, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _context.AuditLogs
                .Include(al => al.User)
                .Where(al => al.Action == action);

            if (fromDate.HasValue)
                query = query.Where(al => al.Timestamp >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(al => al.Timestamp <= toDate.Value);

            return await query
                .OrderByDescending(al => al.Timestamp)
                .ToListAsync();
        }

        public async Task<IEnumerable<AuditLog>> GetEntityLogsAsync(string entityType, Guid entityId)
        {
            return await _context.AuditLogs
                .Include(al => al.User)
                .Where(al => al.EntityType == entityType && al.EntityId == entityId)
                .OrderByDescending(al => al.Timestamp)
                .ToListAsync();
        }

        public async Task<int> ClearOldLogsAsync(int daysToKeep)
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-daysToKeep);
            var oldLogs = await _context.AuditLogs
                .Where(al => al.Timestamp < cutoffDate)
                .ToListAsync();

            _context.AuditLogs.RemoveRange(oldLogs);
            return await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<string>> GetDistinctActionsAsync()
        {
            return await _context.AuditLogs
                .Select(al => al.Action)
                .Distinct()
                .OrderBy(action => action)
                .ToListAsync();
        }

        public async Task<IEnumerable<string>> GetDistinctEntityTypesAsync()
        {
            return await _context.AuditLogs
                .Where(al => al.EntityType != null)
                .Select(al => al.EntityType)
                .Distinct()
                .OrderBy(entityType => entityType)
                .ToListAsync();
        }
    }

    //public interface IAuditLogRepository : IRepository<AuditLog>
    //{
    //    Task<IEnumerable<AuditLog>> GetLogsByDateRangeAsync(DateTime startDate, DateTime endDate);
    //    Task<IEnumerable<AuditLog>> GetLogsByUserAsync(Guid userId, DateTime? fromDate = null, DateTime? toDate = null);
    //    Task<IEnumerable<AuditLog>> GetLogsByActionAsync(string action, DateTime? fromDate = null, DateTime? toDate = null);
    //    Task<IEnumerable<AuditLog>> GetEntityLogsAsync(string entityType, Guid entityId);
    //    Task<int> ClearOldLogsAsync(int daysToKeep);
    //    Task<IEnumerable<string>> GetDistinctActionsAsync();
    //    Task<IEnumerable<string>> GetDistinctEntityTypesAsync();
    //}
}