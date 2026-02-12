// AppointmentManagementSystem.Infrastructure/Data/Repositories/TrainingProgressRepository.cs
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.Data.Repositories
{
    public class TrainingProgressRepository : Repository<TrainingProgress>, ITrainingProgressRepository
    {
        public TrainingProgressRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<TrainingProgress> GetByAppointmentAndModuleAsync(Guid appointmentId, Guid moduleId)
        {
            return await _context.TrainingProgress
                .Include(tp => tp.Module)
                .FirstOrDefaultAsync(tp => tp.AppointmentId == appointmentId && tp.ModuleId == moduleId);
        }

        public async Task<IEnumerable<TrainingProgress>> GetAppointmentProgressAsync(Guid appointmentId)
        {
            return await _context.TrainingProgress
                .Include(tp => tp.Module)
                .Where(tp => tp.AppointmentId == appointmentId)
                .OrderBy(tp => tp.Module.ModuleCode)
                .ToListAsync();
        }

        public async Task<IEnumerable<TrainingProgress>> GetUserProgressAsync(Guid userId)
        {
            return await _context.TrainingProgress
                .Include(tp => tp.Module)
                .Include(tp => tp.Appointment)
                .Where(tp => tp.UserId == userId)
                .OrderByDescending(tp => tp.LastAccessed)
                .ToListAsync();
        }

        public async Task<decimal> GetOverallProgressAsync(Guid appointmentId)
        {
            var progress = await _context.TrainingProgress
                .Where(tp => tp.AppointmentId == appointmentId)
                .ToListAsync();

            if (!progress.Any())
                return 0;

            return progress.Average(p => p.ProgressPercentage);
        }

        public async Task<bool> IsTrainingCompleteAsync(Guid appointmentId)
        {
            var mandatoryModules = await _context.TrainingModules
                .Where(tm => tm.IsActive && tm.IsMandatory)
                .Select(tm => tm.Id)
                .ToListAsync();

            var completedModules = await _context.TrainingProgress
                .Where(tp => tp.AppointmentId == appointmentId && tp.IsCompleted)
                .Select(tp => tp.ModuleId)
                .ToListAsync();

            return mandatoryModules.All(moduleId => completedModules.Contains(moduleId));
        }

        public async Task<bool> UpdateProgressAsync(Guid appointmentId, Guid moduleId, decimal progressPercentage, bool markAsCompleted = false)
        {
            var trainingProgress = await _context.TrainingProgress
                .FirstOrDefaultAsync(tp => tp.AppointmentId == appointmentId && tp.ModuleId == moduleId);

            if (trainingProgress == null)
                return false;

            trainingProgress.ProgressPercentage = progressPercentage;
            trainingProgress.LastAccessed = DateTime.UtcNow;

            if (markAsCompleted && !trainingProgress.IsCompleted)
            {
                trainingProgress.IsCompleted = true;
                trainingProgress.CompletedAt = DateTime.UtcNow;
                if (trainingProgress.StartTime == null)
                    trainingProgress.StartTime = DateTime.UtcNow.AddMinutes(-30); // Estimate start time
                trainingProgress.EndTime = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> StartTrainingAsync(Guid appointmentId, Guid moduleId)
        {
            var existing = await _context.TrainingProgress
                .FirstOrDefaultAsync(tp => tp.AppointmentId == appointmentId && tp.ModuleId == moduleId);

            if (existing != null)
            {
                existing.StartTime = DateTime.UtcNow;
                existing.LastAccessed = DateTime.UtcNow;
            }
            else
            {
                var trainingProgress = new TrainingProgress
                {
                    Id = Guid.NewGuid(),
                    AppointmentId = appointmentId,
                    ModuleId = moduleId,
                    UserId = await GetUserIdFromAppointmentAsync(appointmentId),
                    StartTime = DateTime.UtcNow,
                    LastAccessed = DateTime.UtcNow,
                    ProgressPercentage = 0,
                    IsCompleted = false
                };
                await _context.TrainingProgress.AddAsync(trainingProgress);
            }

            await _context.SaveChangesAsync();
            return true;
        }

        private async Task<Guid> GetUserIdFromAppointmentAsync(Guid appointmentId)
        {
            var appointment = await _context.Appointments.FindAsync(appointmentId);
            return appointment?.UserId ?? Guid.Empty;
        }
    }

    //public interface ITrainingProgressRepository : IRepository<TrainingProgress>
    //{
    //    Task<TrainingProgress> GetByAppointmentAndModuleAsync(Guid appointmentId, Guid moduleId);
    //    Task<IEnumerable<TrainingProgress>> GetAppointmentProgressAsync(Guid appointmentId);
    //    Task<IEnumerable<TrainingProgress>> GetUserProgressAsync(Guid userId);
    //    Task<decimal> GetOverallProgressAsync(Guid appointmentId);
    //    Task<bool> IsTrainingCompleteAsync(Guid appointmentId);
    //    Task<bool> UpdateProgressAsync(Guid appointmentId, Guid moduleId, decimal progressPercentage, bool markAsCompleted = false);
    //    Task<bool> StartTrainingAsync(Guid appointmentId, Guid moduleId);
    //}
}