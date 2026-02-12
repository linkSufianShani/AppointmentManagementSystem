// AppointmentManagementSystem.Infrastructure/Data/Repositories/HolidayRepository.cs
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.Data.Repositories
{
    public class HolidayRepository : Repository<Holiday>, IHolidayRepository
    {
        public HolidayRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<bool> IsHolidayAsync(DateTime date)
        {
            return await _context.Holidays
                .AnyAsync(h => h.HolidayDate.Date == date.Date);
        }

        public async Task<IEnumerable<Holiday>> GetHolidaysByYearAsync(int year)
        {
            return await _context.Holidays
                .Where(h => h.HolidayDate.Year == year)
                .OrderBy(h => h.HolidayDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Holiday>> GetHolidaysByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _context.Holidays
                .Where(h => h.HolidayDate >= startDate && h.HolidayDate <= endDate)
                .OrderBy(h => h.HolidayDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Holiday>> GetHolidaysByTypeAsync(string holidayType)
        {
            return await _context.Holidays
                .Where(h => h.HolidayType == holidayType)
                .OrderBy(h => h.HolidayDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<DateTime>> GetHolidayDatesAsync(DateTime startDate, DateTime endDate)
        {
            return await _context.Holidays
                .Where(h => h.HolidayDate >= startDate && h.HolidayDate <= endDate)
                .Select(h => h.HolidayDate)
                .OrderBy(d => d)
                .ToListAsync();
        }

        public async Task<bool> AddRecurringHolidayAsync(Holiday holiday, int yearsToAdd)
        {
            var holidays = new List<Holiday>();
            for (int i = 0; i <= yearsToAdd; i++)
            {
                var newHoliday = new Holiday
                {
                    Id = Guid.NewGuid(),
                    HolidayDate = holiday.HolidayDate.AddYears(i),
                    Name = holiday.Name,
                    Description = holiday.Description,
                    HolidayType = holiday.HolidayType,
                    IsRecurring = true,
                    CreatedBy = holiday.CreatedBy,
                    CreatedAt = DateTime.UtcNow
                };
                holidays.Add(newHoliday);
            }

            await _context.Holidays.AddRangeAsync(holidays);
            await _context.SaveChangesAsync();
            return true;
        }
    }

    //public interface IHolidayRepository : IRepository<Holiday>
    //{
    //    Task<bool> IsHolidayAsync(DateTime date);
    //    Task<IEnumerable<Holiday>> GetHolidaysByYearAsync(int year);
    //    Task<IEnumerable<Holiday>> GetHolidaysByDateRangeAsync(DateTime startDate, DateTime endDate);
    //    Task<IEnumerable<Holiday>> GetHolidaysByTypeAsync(string holidayType);
    //    Task<IEnumerable<DateTime>> GetHolidayDatesAsync(DateTime startDate, DateTime endDate);
    //    Task<bool> AddRecurringHolidayAsync(Holiday holiday, int yearsToAdd);
    //}
}