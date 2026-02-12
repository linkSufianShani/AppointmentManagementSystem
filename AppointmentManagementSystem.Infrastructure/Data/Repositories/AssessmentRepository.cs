// AppointmentManagementSystem.Infrastructure/Data/Repositories/AssessmentRepository.cs
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.Data.Repositories
{
    public class AssessmentRepository : Repository<Assessment>, IAssessmentRepository
    {
        public AssessmentRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<Assessment> GetByAppointmentAsync(Guid appointmentId)
        {
            return await _context.Assessments
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);
        }

        public async Task<IEnumerable<Assessment>> GetUserAssessmentsAsync(Guid userId)
        {
            return await _context.Assessments
                .Include(a => a.Appointment)
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.AssessmentDate)
                .ToListAsync();
        }

        public async Task<Assessment> GetLatestAssessmentAsync(Guid appointmentId)
        {
            return await _context.Assessments
                .Where(a => a.AppointmentId == appointmentId)
                .OrderByDescending(a => a.AssessmentDate)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> HasPassedAssessmentAsync(Guid appointmentId)
        {
            return await _context.Assessments
                .AnyAsync(a => a.AppointmentId == appointmentId && a.Passed == true);
        }

        public async Task<int> GetRetakeCountAsync(Guid appointmentId)
        {
            return await _context.Assessments
                .CountAsync(a => a.AppointmentId == appointmentId);
        }

        public async Task<decimal> GetAverageScoreAsync(Guid userId)
        {
            var scores = await _context.Assessments
                .Where(a => a.UserId == userId && a.Score.HasValue)
                .Select(a => a.Score.Value)
                .ToListAsync();

            return scores.Any() ? scores.Average() : 0;
        }

        public async Task<bool> CanRetakeAssessmentAsync(Guid appointmentId)
        {
            var assessment = await GetLatestAssessmentAsync(appointmentId);
            if (assessment == null)
                return true;

            if (!assessment.IsRetakeAllowed)
                return false;

            var retakeCount = await GetRetakeCountAsync(appointmentId);
            return retakeCount < assessment.MaxRetakes;
        }

        public async Task<IEnumerable<Assessment>> GetFailedAssessmentsAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _context.Assessments
                .Include(a => a.User)
                .Include(a => a.Appointment)
                .ThenInclude(ap => ap.TrainingCenter)
                .Where(a => a.Passed == false);

            if (fromDate.HasValue)
                query = query.Where(a => a.AssessmentDate >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(a => a.AssessmentDate <= toDate.Value);

            return await query
                .OrderByDescending(a => a.AssessmentDate)
                .ToListAsync();
        }
    }

    //public interface IAssessmentRepository : IRepository<Assessment>
    //{
    //    Task<Assessment> GetByAppointmentAsync(Guid appointmentId);
    //    Task<IEnumerable<Assessment>> GetUserAssessmentsAsync(Guid userId);
    //    Task<Assessment> GetLatestAssessmentAsync(Guid appointmentId);
    //    Task<bool> HasPassedAssessmentAsync(Guid appointmentId);
    //    Task<int> GetRetakeCountAsync(Guid appointmentId);
    //    Task<decimal> GetAverageScoreAsync(Guid userId);
    //    Task<bool> CanRetakeAssessmentAsync(Guid appointmentId);
    //    Task<IEnumerable<Assessment>> GetFailedAssessmentsAsync(DateTime? fromDate = null, DateTime? toDate = null);
    //}
}