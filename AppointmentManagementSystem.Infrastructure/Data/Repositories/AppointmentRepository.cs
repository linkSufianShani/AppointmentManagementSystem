// AppointmentManagementSystem.Infrastructure/Data/Repositories/AppointmentRepository.cs
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Enums;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.Data.Repositories
{
    public class AppointmentRepository : Repository<Appointment>, IAppointmentRepository
    {
        public AppointmentRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<Appointment> GetByAppointmentNumberAsync(string appointmentNumber)
        {
            return await _context.Appointments
                .Include(a => a.User)
                .Include(a => a.TrainingCenter)
                .Include(a => a.Slot)
                .FirstOrDefaultAsync(a => a.AppointmentNumber == appointmentNumber);
        }

        public async Task<IEnumerable<Appointment>> GetUserAppointmentsAsync(Guid userId)
        {
            return await _context.Appointments
                .Include(a => a.TrainingCenter)
                .Include(a => a.Slot)
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.AppointmentDate)
                .ThenByDescending(a => a.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<Appointment>> GetCenterAppointmentsAsync(Guid centerId, DateTime date)
        {
            return await _context.Appointments
                .Include(a => a.User)
                .Include(a => a.Slot)
                .Where(a => a.TrainingCenterId == centerId && a.AppointmentDate == date)
                .OrderBy(a => a.AppointmentTime)
                .ToListAsync();
        }

        public async Task<IEnumerable<Appointment>> GetAppointmentsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _context.Appointments
                .Include(a => a.User)
                .Include(a => a.TrainingCenter)
                .Where(a => a.AppointmentDate >= startDate && a.AppointmentDate <= endDate)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Appointment>> GetExpiredPendingAppointmentsAsync()
        {
            return await _context.Appointments
                .Where(a => a.StatusId == (int)AppointmentStatus.Pending
                    && a.PaymentStatusId == (int)PaymentStatus.Pending
                    && a.HoldExpiry < DateTime.UtcNow)
                .ToListAsync();
        }

        public async Task<Appointment> GetActiveAppointmentByUserIdAsync(Guid userId)
        {
            return await _context.Appointments
                .Include(a => a.TrainingCenter)
                .Include(a => a.Slot)
                .FirstOrDefaultAsync(a => a.UserId == userId
                    && (a.StatusId == (int)AppointmentStatus.Pending
                        || a.StatusId == (int)AppointmentStatus.Booked
                        || a.StatusId == (int)AppointmentStatus.Confirmed));
        }

        public async Task<bool> HasActiveAppointmentAsync(Guid userId)
        {
            return await _context.Appointments
                .AnyAsync(a => a.UserId == userId
                    && (a.StatusId == (int)AppointmentStatus.Pending
                        || a.StatusId == (int)AppointmentStatus.Booked
                        || a.StatusId == (int)AppointmentStatus.Confirmed));
        }

        public async Task<IEnumerable<Appointment>> GetAppointmentsByStatusAsync(int statusId)
        {
            return await _context.Appointments
                .Include(a => a.User)
                .Include(a => a.TrainingCenter)
                .Where(a => a.StatusId == statusId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Appointment>> GetTodayAppointmentsByCenterAsync(Guid centerId)
        {
            var today = DateTime.Today;
            return await _context.Appointments
                .Include(a => a.User)
                .Where(a => a.TrainingCenterId == centerId
                    && a.AppointmentDate == today
                    && (a.StatusId == (int)AppointmentStatus.Confirmed
                        || a.StatusId == (int)AppointmentStatus.Booked))
                .OrderBy(a => a.AppointmentTime)
                .ToListAsync();
        }
    }

    //public interface IUserRepository : IRepository<User>
    //{
    //    Task<User> GetByCNICAsync(string cnic);
    //    Task<User> GetByPhoneNumberAsync(string phoneNumber);
    //    Task<IEnumerable<User>> GetUsersByRoleAsync(int roleId);
    //    Task<bool> CNICExistsAsync(string cnic);
    //    Task<bool> PhoneNumberExistsAsync(string phoneNumber);
    //    Task UpdateLastLoginAsync(Guid userId);
    //    Task UpdateOTPAsync(Guid userId, string otp, DateTime expiry);
    //}

    //public interface IAppointmentRepository : IRepository<Appointment>
    //{
    //    Task<Appointment> GetByAppointmentNumberAsync(string appointmentNumber);
    //    Task<IEnumerable<Appointment>> GetUserAppointmentsAsync(Guid userId);
    //    Task<IEnumerable<Appointment>> GetCenterAppointmentsAsync(Guid centerId, DateTime date);
    //    Task<IEnumerable<Appointment>> GetAppointmentsByDateRangeAsync(DateTime startDate, DateTime endDate);
    //    Task<IEnumerable<Appointment>> GetExpiredPendingAppointmentsAsync();
    //    Task<Appointment> GetActiveAppointmentByUserIdAsync(Guid userId);
    //    Task<bool> HasActiveAppointmentAsync(Guid userId);
    //    Task<IEnumerable<Appointment>> GetAppointmentsByStatusAsync(int statusId);
    //    Task<IEnumerable<Appointment>> GetTodayAppointmentsByCenterAsync(Guid centerId);
    //}
}