// AppointmentManagementSystem.Infrastructure/Data/Repositories/TrainingCenterRepository.cs
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.Data.Repositories
{
    public class TrainingCenterRepository : Repository<TrainingCenter>, ITrainingCenterRepository
    {
        public TrainingCenterRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<TrainingCenter> GetByCenterCodeAsync(string centerCode)
        {
            return await _context.TrainingCenters
                .FirstOrDefaultAsync(tc => tc.CenterCode == centerCode);
        }

        public async Task<IEnumerable<TrainingCenter>> GetCentersByCityAsync(string city)
        {
            return await _context.TrainingCenters
                .Where(tc => tc.City == city && tc.IsActive && tc.IsApproved)
                .OrderBy(tc => tc.CenterName)
                .ToListAsync();
        }

        public async Task<IEnumerable<TrainingCenter>> GetApprovedCentersAsync()
        {
            return await _context.TrainingCenters
                .Where(tc => tc.IsActive && tc.IsApproved)
                .OrderBy(tc => tc.City)
                .ThenBy(tc => tc.CenterName)
                .ToListAsync();
        }

        public async Task<IEnumerable<TrainingCenter>> GetPendingApprovalCentersAsync()
        {
            return await _context.TrainingCenters
                .Where(tc => tc.IsActive && !tc.IsApproved)
                .Include(tc => tc.Approver)
                .OrderBy(tc => tc.CreatedAt)
                .ToListAsync();
        }

        public async Task<bool> IncrementAllocationAsync(Guid centerId)
        {
            var center = await _context.TrainingCenters.FindAsync(centerId);
            if (center == null || center.CurrentAllocation >= center.DailyQuota)
                return false;

            center.CurrentAllocation++;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DecrementAllocationAsync(Guid centerId)
        {
            var center = await _context.TrainingCenters.FindAsync(centerId);
            if (center == null || center.CurrentAllocation <= 0)
                return false;

            center.CurrentAllocation--;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<string>> GetAvailableCitiesAsync()
        {
            return await _context.TrainingCenters
                .Where(tc => tc.IsActive && tc.IsApproved)
                .Select(tc => tc.City)
                .Distinct()
                .OrderBy(city => city)
                .ToListAsync();
        }

        public async Task<IEnumerable<TrainingCenter>> SearchCentersAsync(string searchTerm)
        {
            return await _context.TrainingCenters
                .Where(tc => tc.IsActive && tc.IsApproved &&
                    (tc.CenterName.Contains(searchTerm) ||
                     tc.CenterCode.Contains(searchTerm) ||
                     tc.City.Contains(searchTerm) ||
                     tc.ContactPerson.Contains(searchTerm)))
                .ToListAsync();
        }
    }

    //public interface ITrainingCenterRepository : IRepository<TrainingCenter>
    //{
    //    Task<TrainingCenter> GetByCenterCodeAsync(string centerCode);
    //    Task<IEnumerable<TrainingCenter>> GetCentersByCityAsync(string city);
    //    Task<IEnumerable<TrainingCenter>> GetApprovedCentersAsync();
    //    Task<IEnumerable<TrainingCenter>> GetPendingApprovalCentersAsync();
    //    Task<bool> IncrementAllocationAsync(Guid centerId);
    //    Task<bool> DecrementAllocationAsync(Guid centerId);
    //    Task<IEnumerable<string>> GetAvailableCitiesAsync();
    //    Task<IEnumerable<TrainingCenter>> SearchCentersAsync(string searchTerm);
    //}
}