// AppointmentManagementSystem.Infrastructure/Data/Repositories/AppointmentSlotRepository.cs
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.Data.Repositories
{
    public class AppointmentSlotRepository : Repository<AppointmentSlot>, IAppointmentSlotRepository
    {
        public AppointmentSlotRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<AppointmentSlot>> GetAvailableSlotsAsync(string city, DateTime date)
        {
            return await _context.AppointmentSlots
                .Include(s => s.TrainingCenter)
                .Where(s => s.TrainingCenter.City == city
                    && s.SlotDate == date
                    && s.IsActive
                    && !s.IsHoliday
                    && s.BookedCount < s.MaxCapacity)
                .OrderBy(s => s.StartTime)
                .ToListAsync();
        }

        public async Task<IEnumerable<AppointmentSlot>> GetSlotsByCenterAndDateAsync(Guid centerId, DateTime date)
        {
            return await _context.AppointmentSlots
                .Where(s => s.TrainingCenterId == centerId
                    && s.SlotDate == date
                    && s.IsActive)
                .OrderBy(s => s.StartTime)
                .ToListAsync();
        }

        public async Task<AppointmentSlot> GetNextAvailableSlotAsync(string city, DateTime fromDate)
        {
            return await _context.AppointmentSlots
                .Include(s => s.TrainingCenter)
                .Where(s => s.TrainingCenter.City == city
                    && s.SlotDate >= fromDate
                    && s.IsActive
                    && !s.IsHoliday
                    && s.BookedCount < s.MaxCapacity)
                .OrderBy(s => s.SlotDate)
                .ThenBy(s => s.StartTime)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> HasAvailableSlotAsync(Guid slotId)
        {
            var slot = await _context.AppointmentSlots.FindAsync(slotId);
            return slot != null && slot.IsActive && !slot.IsHoliday && slot.BookedCount < slot.MaxCapacity;
        }

        public async Task<bool> IncrementBookedCountAsync(Guid slotId)
        {
            var slot = await _context.AppointmentSlots.FindAsync(slotId);
            if (slot == null || slot.BookedCount >= slot.MaxCapacity)
                return false;

            slot.BookedCount++;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DecrementBookedCountAsync(Guid slotId)
        {
            var slot = await _context.AppointmentSlots.FindAsync(slotId);
            if (slot == null || slot.BookedCount <= 0)
                return false;

            slot.BookedCount--;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<DateTime>> GetAvailableDatesAsync(string city, DateTime startDate, DateTime endDate)
        {
            return await _context.AppointmentSlots
                .Include(s => s.TrainingCenter)
                .Where(s => s.TrainingCenter.City == city
                    && s.SlotDate >= startDate
                    && s.SlotDate <= endDate
                    && s.IsActive
                    && !s.IsHoliday
                    && s.BookedCount < s.MaxCapacity)
                .Select(s => s.SlotDate)
                .Distinct()
                .OrderBy(d => d)
                .ToListAsync();
        }

        public async Task<IEnumerable<AppointmentSlot>> GetSlotsWithCapacityAsync(string city, DateTime date, int requiredCapacity)
        {
            return await _context.AppointmentSlots
                .Include(s => s.TrainingCenter)
                .Where(s => s.TrainingCenter.City == city
                    && s.SlotDate == date
                    && s.IsActive
                    && !s.IsHoliday
                    && (s.MaxCapacity - s.BookedCount) >= requiredCapacity)
                .OrderBy(s => s.StartTime)
                .ToListAsync();
        }
    }

    //public interface IAppointmentSlotRepository : IRepository<AppointmentSlot>
    //{
    //    Task<IEnumerable<AppointmentSlot>> GetAvailableSlotsAsync(string city, DateTime date);
    //    Task<IEnumerable<AppointmentSlot>> GetSlotsByCenterAndDateAsync(Guid centerId, DateTime date);
    //    Task<AppointmentSlot> GetNextAvailableSlotAsync(string city, DateTime fromDate);
    //    Task<bool> HasAvailableSlotAsync(Guid slotId);
    //    Task<bool> IncrementBookedCountAsync(Guid slotId);
    //    Task<bool> DecrementBookedCountAsync(Guid slotId);
    //    Task<IEnumerable<DateTime>> GetAvailableDatesAsync(string city, DateTime startDate, DateTime endDate);
    //    Task<IEnumerable<AppointmentSlot>> GetSlotsWithCapacityAsync(string city, DateTime date, int requiredCapacity);
    //}
}