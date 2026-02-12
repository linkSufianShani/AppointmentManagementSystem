// AppointmentManagementSystem.Infrastructure/Data/Repositories/DocumentRepository.cs
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.Data.Repositories
{
    public class DocumentRepository : Repository<Document>, IDocumentRepository
    {
        public DocumentRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<Document>> GetUserDocumentsAsync(Guid userId, string documentType = null)
        {
            var query = _context.Documents
                .Include(d => d.Verifier)
                .Where(d => d.UserId == userId && d.IsActive);

            if (!string.IsNullOrEmpty(documentType))
                query = query.Where(d => d.DocumentType == documentType);

            return await query
                .OrderByDescending(d => d.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<Document>> GetUnverifiedDocumentsAsync(string documentType = null)
        {
            var query = _context.Documents
                .Include(d => d.User)
                .Where(d => !d.IsVerified && d.IsActive);

            if (!string.IsNullOrEmpty(documentType))
                query = query.Where(d => d.DocumentType == documentType);

            return await query
                .OrderBy(d => d.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<Document>> GetDocumentsByTypeAsync(string documentType)
        {
            return await _context.Documents
                .Include(d => d.User)
                .Where(d => d.DocumentType == documentType && d.IsActive)
                .OrderByDescending(d => d.CreatedAt)
                .ToListAsync();
        }

        public async Task<Document> GetCNICDocumentAsync(Guid userId)
        {
            return await _context.Documents
                .FirstOrDefaultAsync(d => d.UserId == userId
                    && d.DocumentType == "CNIC"
                    && d.IsActive);
        }

        public async Task<bool> VerifyDocumentAsync(Guid documentId, Guid verifiedBy)
        {
            var document = await _context.Documents.FindAsync(documentId);
            if (document == null)
                return false;

            document.IsVerified = true;
            document.VerifiedBy = verifiedBy;
            document.VerifiedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<Document>> GetTrainingReportsAsync(Guid centerId, DateTime? date = null)
        {
            var query = _context.Documents
                .Include(d => d.User)
                .Where(d => d.DocumentType == "TrainingReport" && d.IsActive);

            if (date.HasValue)
                query = query.Where(d => d.CreatedAt.Date == date.Value.Date);

            return await query
                .OrderByDescending(d => d.CreatedAt)
                .ToListAsync();
        }
    }

    //public interface IDocumentRepository : IRepository<Document>
    //{
    //    Task<IEnumerable<Document>> GetUserDocumentsAsync(Guid userId, string documentType = null);
    //    Task<IEnumerable<Document>> GetUnverifiedDocumentsAsync(string documentType = null);
    //    Task<IEnumerable<Document>> GetDocumentsByTypeAsync(string documentType);
    //    Task<Document> GetCNICDocumentAsync(Guid userId);
    //    Task<bool> VerifyDocumentAsync(Guid documentId, Guid verifiedBy);
    //    Task<IEnumerable<Document>> GetTrainingReportsAsync(Guid centerId, DateTime? date = null);
    //}
}