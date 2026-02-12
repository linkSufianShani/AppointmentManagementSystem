// AppointmentManagementSystem.Infrastructure/Data/Repositories/OEPRepository.cs
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.Data.Repositories
{
    public class OEPRepository : Repository<OEP>, IOEPRepository
    {
        public OEPRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<OEP> GetByLicenseNumberAsync(string licenseNumber)
        {
            return await _context.OEPs
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.LicenseNumber == licenseNumber && o.IsActive);
        }

        public async Task<OEP> GetByUserIdAsync(Guid userId)
        {
            return await _context.OEPs
                .FirstOrDefaultAsync(o => o.UserId == userId && o.IsActive);
        }

        public async Task<IEnumerable<OEP>> GetActiveOEPsAsync()
        {
            return await _context.OEPs
                .Include(o => o.User)
                .Where(o => o.IsActive && o.IsGovernmentLicensed)
                .OrderBy(o => o.OrganizationName)
                .ToListAsync();
        }

        public async Task<IEnumerable<OEP>> GetOEPsWithCandidatesCountAsync()
        {
            return await _context.OEPs
                .Include(o => o.User)
                .Include(o => o.Appointments)
                .Where(o => o.IsActive)
                .Select(o => new OEP
                {
                    Id = o.Id,
                    LicenseNumber = o.LicenseNumber,
                    OrganizationName = o.OrganizationName,
                    ContactPerson = o.ContactPerson,
                    ContactPhone = o.ContactPhone,
                    Email = o.Email,
                    IsActive = o.IsActive,
                    User = o.User,
                    Appointments = o.Appointments
                })
                .OrderByDescending(o => o.Appointments.Count)
                .ToListAsync();
        }

        public async Task<bool> IsLicenseNumberUniqueAsync(string licenseNumber)
        {
            return !await _context.OEPs
                .AnyAsync(o => o.LicenseNumber == licenseNumber && o.IsActive);
        }

        public async Task<int> GetCandidateCountAsync(Guid oepId)
        {
            return await _context.Appointments
                .CountAsync(a => a.OEPId == oepId);
        }

        public async Task<IEnumerable<Appointment>> GetOEPAppointmentsAsync(Guid oepId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _context.Appointments
                .Include(a => a.User)
                .Include(a => a.TrainingCenter)
                .Where(a => a.OEPId == oepId);

            if (fromDate.HasValue)
                query = query.Where(a => a.AppointmentDate >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(a => a.AppointmentDate <= toDate.Value);

            return await query
                .OrderByDescending(a => a.AppointmentDate)
                .ThenByDescending(a => a.CreatedAt)
                .ToListAsync();
        }
    }

    //public interface IOEPRepository : IRepository<OEP>
    //{
    //    Task<OEP> GetByLicenseNumberAsync(string licenseNumber);
    //    Task<OEP> GetByUserIdAsync(Guid userId);
    //    Task<IEnumerable<OEP>> GetActiveOEPsAsync();
    //    Task<IEnumerable<OEP>> GetOEPsWithCandidatesCountAsync();
    //    Task<bool> IsLicenseNumberUniqueAsync(string licenseNumber);
    //    Task<int> GetCandidateCountAsync(Guid oepId);
    //    Task<IEnumerable<Appointment>> GetOEPAppointmentsAsync(Guid oepId, DateTime? fromDate = null, DateTime? toDate = null);
    //}
}