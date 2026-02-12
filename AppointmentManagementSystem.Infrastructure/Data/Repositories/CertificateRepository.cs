// AppointmentManagementSystem.Infrastructure/Data/Repositories/CertificateRepository.cs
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
    public class CertificateRepository : Repository<Certificate>, ICertificateRepository
    {
        public CertificateRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<Certificate> GetByCertificateNumberAsync(string certificateNumber)
        {
            return await _context.Certificates
                .Include(c => c.User)
                .Include(c => c.TrainingCenter)
                .Include(c => c.Appointment)
                .FirstOrDefaultAsync(c => c.CertificateNumber == certificateNumber);
        }

        public async Task<IEnumerable<Certificate>> GetUserCertificatesAsync(Guid userId)
        {
            return await _context.Certificates
                .Include(c => c.TrainingCenter)
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.IssueDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Certificate>> GetCenterCertificatesAsync(Guid centerId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _context.Certificates
                .Include(c => c.User)
                .Where(c => c.TrainingCenterId == centerId);

            if (fromDate.HasValue)
                query = query.Where(c => c.IssueDate >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(c => c.IssueDate <= toDate.Value);

            return await query
                .OrderByDescending(c => c.IssueDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Certificate>> GetCertificatesByStatusAsync(int statusId)
        {
            return await _context.Certificates
                .Include(c => c.User)
                .Include(c => c.TrainingCenter)
                .Where(c => c.StatusId == statusId)
                .OrderByDescending(c => c.IssueDate)
                .ToListAsync();
        }

        public async Task<Certificate> GetCertificateByAppointmentAsync(Guid appointmentId)
        {
            return await _context.Certificates
                .FirstOrDefaultAsync(c => c.AppointmentId == appointmentId);
        }

        public async Task<bool> VerifyCertificateAsync(string certificateNumber, Guid verifiedBy)
        {
            var certificate = await _context.Certificates
                .FirstOrDefaultAsync(c => c.CertificateNumber == certificateNumber);

            if (certificate == null)
                return false;

            certificate.StatusId = (int)CertificationStatus.Certified;
            certificate.VerifiedBy = verifiedBy;
            certificate.VerifiedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<Certificate>> SearchCertificatesAsync(string searchTerm)
        {
            return await _context.Certificates
                .Include(c => c.User)
                .Include(c => c.TrainingCenter)
                .Where(c => c.CertificateNumber.Contains(searchTerm) ||
                           c.User.FullName.Contains(searchTerm) ||
                           c.User.CNIC.Contains(searchTerm))
                .OrderByDescending(c => c.IssueDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Certificate>> GetExpiringCertificatesAsync(int daysBeforeExpiry)
        {
            var expiryDate = DateTime.UtcNow.AddDays(daysBeforeExpiry);
            return await _context.Certificates
                .Include(c => c.User)
                .Where(c => c.ExpiryDate.HasValue && c.ExpiryDate <= expiryDate)
                .OrderBy(c => c.ExpiryDate)
                .ToListAsync();
        }
    }

    //public interface ICertificateRepository : IRepository<Certificate>
    //{
    //    Task<Certificate> GetByCertificateNumberAsync(string certificateNumber);
    //    Task<IEnumerable<Certificate>> GetUserCertificatesAsync(Guid userId);
    //    Task<IEnumerable<Certificate>> GetCenterCertificatesAsync(Guid centerId, DateTime? fromDate = null, DateTime? toDate = null);
    //    Task<IEnumerable<Certificate>> GetCertificatesByStatusAsync(int statusId);
    //    Task<Certificate> GetCertificateByAppointmentAsync(Guid appointmentId);
    //    Task<bool> VerifyCertificateAsync(string certificateNumber, Guid verifiedBy);
    //    Task<IEnumerable<Certificate>> SearchCertificatesAsync(string searchTerm);
    //    Task<IEnumerable<Certificate>> GetExpiringCertificatesAsync(int daysBeforeExpiry);
    //}
}