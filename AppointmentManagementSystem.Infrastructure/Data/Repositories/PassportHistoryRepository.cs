// AppointmentManagementSystem.Infrastructure/Data/Repositories/PassportHistoryRepository.cs
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.Data.Repositories
{
    public class PassportHistoryRepository : Repository<PassportHistory>, IPassportHistoryRepository
    {
        public PassportHistoryRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<PassportHistory>> GetUserPassportHistoryAsync(Guid userId)
        {
            return await _context.PassportHistories
                .Include(ph => ph.Creator)
                .Where(ph => ph.UserId == userId)
                .OrderByDescending(ph => ph.CreatedAt)
                .ToListAsync();
        }

        public async Task<PassportHistory> GetActivePassportAsync(Guid userId)
        {
            return await _context.PassportHistories
                .FirstOrDefaultAsync(ph => ph.UserId == userId && ph.IsActive);
        }

        public async Task<bool> DeactivateOldPassportsAsync(Guid userId)
        {
            var oldPassports = await _context.PassportHistories
                .Where(ph => ph.UserId == userId && ph.IsActive)
                .ToListAsync();

            foreach (var passport in oldPassports)
            {
                passport.IsActive = false;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<int> GetNextSequenceNumberAsync(Guid userId)
        {
            var maxSequence = await _context.PassportHistories
                .Where(ph => ph.UserId == userId)
                .MaxAsync(ph => (int?)ph.SequenceNumber) ?? 0;

            return maxSequence + 1;
        }

        public async Task<bool> IsPassportNumberUniqueAsync(string passportNumber)
        {
            return !await _context.PassportHistories
                .AnyAsync(ph => ph.PassportNumber == passportNumber && ph.IsActive);
        }

        public async Task<PassportHistory> GetPassportByNumberAsync(string passportNumber)
        {
            return await _context.PassportHistories
                .Include(ph => ph.User)
                .FirstOrDefaultAsync(ph => ph.PassportNumber == passportNumber);
        }

        public async Task<IEnumerable<PassportHistory>> SearchPassportsAsync(string searchTerm)
        {
            return await _context.PassportHistories
                .Include(ph => ph.User)
                .Where(ph => ph.PassportNumber.Contains(searchTerm) ||
                           ph.User.FullName.Contains(searchTerm) ||
                           ph.User.CNIC.Contains(searchTerm))
                .OrderByDescending(ph => ph.CreatedAt)
                .ToListAsync();
        }
    }

    //public interface IPassportHistoryRepository : IRepository<PassportHistory>
    //{
    //    Task<IEnumerable<PassportHistory>> GetUserPassportHistoryAsync(Guid userId);
    //    Task<PassportHistory> GetActivePassportAsync(Guid userId);
    //    Task<bool> DeactivateOldPassportsAsync(Guid userId);
    //    Task<int> GetNextSequenceNumberAsync(Guid userId);
    //    Task<bool> IsPassportNumberUniqueAsync(string passportNumber);
    //    Task<PassportHistory> GetPassportByNumberAsync(string passportNumber);
    //    Task<IEnumerable<PassportHistory>> SearchPassportsAsync(string searchTerm);
    //}
}