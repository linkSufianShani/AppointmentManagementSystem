// AppointmentManagementSystem.Infrastructure/Data/Repositories/TrainingModuleRepository.cs
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.Data.Repositories
{
    public class TrainingModuleRepository : Repository<TrainingModule>, ITrainingModuleRepository
    {
        public TrainingModuleRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<TrainingModule> GetByModuleCodeAsync(string moduleCode)
        {
            return await _context.TrainingModules
                .FirstOrDefaultAsync(tm => tm.ModuleCode == moduleCode && tm.IsActive);
        }

        public async Task<IEnumerable<TrainingModule>> GetActiveModulesAsync()
        {
            return await _context.TrainingModules
                .Where(tm => tm.IsActive)
                .OrderBy(tm => tm.ModuleCode)
                .ToListAsync();
        }

        public async Task<IEnumerable<TrainingModule>> GetMandatoryModulesAsync()
        {
            return await _context.TrainingModules
                .Where(tm => tm.IsActive && tm.IsMandatory)
                .OrderBy(tm => tm.ModuleCode)
                .ToListAsync();
        }

        public async Task<IEnumerable<TrainingModule>> GetModulesByTypeAsync(string contentType)
        {
            return await _context.TrainingModules
                .Where(tm => tm.IsActive && tm.ContentType == contentType)
                .OrderBy(tm => tm.ModuleCode)
                .ToListAsync();
        }

        public async Task<bool> IsModuleCodeUniqueAsync(string moduleCode)
        {
            return !await _context.TrainingModules
                .AnyAsync(tm => tm.ModuleCode == moduleCode && tm.IsActive);
        }

        public async Task<IEnumerable<TrainingModule>> GetModulesWithProgressAsync(Guid appointmentId)
        {
            var modules = await _context.TrainingModules
                .Where(tm => tm.IsActive)
                .ToListAsync();

            var progress = await _context.TrainingProgress
                .Where(tp => tp.AppointmentId == appointmentId)
                .ToListAsync();

            foreach (var module in modules)
            {
                var moduleProgress = progress.FirstOrDefault(p => p.ModuleId == module.Id);
                if (moduleProgress != null)
                {
                    // You can add progress info to a DTO if needed
                }
            }

            return modules;
        }
    }

    //public interface ITrainingModuleRepository : IRepository<TrainingModule>
    //{
    //    Task<TrainingModule> GetByModuleCodeAsync(string moduleCode);
    //    Task<IEnumerable<TrainingModule>> GetActiveModulesAsync();
    //    Task<IEnumerable<TrainingModule>> GetMandatoryModulesAsync();
    //    Task<IEnumerable<TrainingModule>> GetModulesByTypeAsync(string contentType);
    //    Task<bool> IsModuleCodeUniqueAsync(string moduleCode);
    //    Task<IEnumerable<TrainingModule>> GetModulesWithProgressAsync(Guid appointmentId);
    //}
}