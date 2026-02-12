// AppointmentManagementSystem.Infrastructure/Data/Repositories/BiometricLogRepository.cs
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.Data.Repositories
{
    public class BiometricLogRepository : Repository<BiometricLog>, IBiometricLogRepository
    {
        public BiometricLogRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<BiometricLog>> GetAppointmentBiometricsAsync(Guid appointmentId)
        {
            return await _context.BiometricLogs
                .Where(bl => bl.AppointmentId == appointmentId)
                .OrderBy(bl => bl.BiometricTime)
                .ToListAsync();
        }

        public async Task<BiometricLog> GetFirstBiometricAsync(Guid appointmentId)
        {
            return await _context.BiometricLogs
                .FirstOrDefaultAsync(bl => bl.AppointmentId == appointmentId
                    && bl.BiometricType == "First");
        }

        public async Task<BiometricLog> GetSecondBiometricAsync(Guid appointmentId)
        {
            return await _context.BiometricLogs
                .FirstOrDefaultAsync(bl => bl.AppointmentId == appointmentId
                    && bl.BiometricType == "Second");
        }

        public async Task<bool> HasFirstBiometricAsync(Guid appointmentId)
        {
            return await _context.BiometricLogs
                .AnyAsync(bl => bl.AppointmentId == appointmentId
                    && bl.BiometricType == "First"
                    && bl.IsVerified);
        }

        public async Task<bool> HasSecondBiometricAsync(Guid appointmentId)
        {
            return await _context.BiometricLogs
                .AnyAsync(bl => bl.AppointmentId == appointmentId
                    && bl.BiometricType == "Second"
                    && bl.IsVerified);
        }

        public async Task<DateTime?> GetFirstBiometricTimeAsync(Guid appointmentId)
        {
            var biometric = await _context.BiometricLogs
                .FirstOrDefaultAsync(bl => bl.AppointmentId == appointmentId
                    && bl.BiometricType == "First");

            return biometric?.BiometricTime;
        }

        public async Task<DateTime?> GetSecondBiometricTimeAsync(Guid appointmentId)
        {
            var biometric = await _context.BiometricLogs
                .FirstOrDefaultAsync(bl => bl.AppointmentId == appointmentId
                    && bl.BiometricType == "Second");

            return biometric?.BiometricTime;
        }

        public async Task<bool> RecordBiometricAsync(Guid appointmentId, Guid userId, string biometricType, string deviceId, string location)
        {
            var biometricLog = new BiometricLog
            {
                Id = Guid.NewGuid(),
                AppointmentId = appointmentId,
                UserId = userId,
                BiometricType = biometricType,
                BiometricTime = DateTime.UtcNow,
                DeviceId = deviceId,
                Location = location,
                IsVerified = true, // Assuming verified by NADRA integration
                CreatedAt = DateTime.UtcNow
            };

            await _context.BiometricLogs.AddAsync(biometricLog);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<TimeSpan?> GetBiometricTimeDifferenceAsync(Guid appointmentId)
        {
            var first = await GetFirstBiometricTimeAsync(appointmentId);
            var second = await GetSecondBiometricTimeAsync(appointmentId);

            if (first.HasValue && second.HasValue)
                return second.Value - first.Value;

            return null;
        }
    }

    //public interface IBiometricLogRepository : IRepository<BiometricLog>
    //{
    //    Task<IEnumerable<BiometricLog>> GetAppointmentBiometricsAsync(Guid appointmentId);
    //    Task<BiometricLog> GetFirstBiometricAsync(Guid appointmentId);
    //    Task<BiometricLog> GetSecondBiometricAsync(Guid appointmentId);
    //    Task<bool> HasFirstBiometricAsync(Guid appointmentId);
    //    Task<bool> HasSecondBiometricAsync(Guid appointmentId);
    //    Task<DateTime?> GetFirstBiometricTimeAsync(Guid appointmentId);
    //    Task<DateTime?> GetSecondBiometricTimeAsync(Guid appointmentId);
    //    Task<bool> RecordBiometricAsync(Guid appointmentId, Guid userId, string biometricType, string deviceId, string location);
    //    Task<TimeSpan?> GetBiometricTimeDifferenceAsync(Guid appointmentId);
    //}
}