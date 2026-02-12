// AppointmentManagementSystem.Core/Interfaces/IDocumentService.cs
using AppointmentManagementSystem.Core.DTOs;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{
    public interface IDocumentService
    {
        Task<ApiResponse<DocumentDto>> UploadDocumentAsync(UploadDocumentRequest request);
        Task<ApiResponse<bool>> VerifyDocumentAsync(VerifyDocumentRequest request, Guid verifiedBy);
        Task<ApiResponse<IEnumerable<DocumentDto>>> GetUserDocumentsAsync(Guid userId);
        Task<ApiResponse<DocumentDto>> GetDocumentByIdAsync(Guid documentId);
        Task<ApiResponse<bool>> DeleteDocumentAsync(Guid documentId);
        Task<ApiResponse<string>> GenerateDocumentUrlAsync(string filePath);
        Task<ApiResponse<bool>> UploadTrainingReportAsync(Guid appointmentId, IFormFile file);
        Task<ApiResponse<IEnumerable<DocumentDto>>> GetTrainingReportsAsync(Guid centerId, DateTime? date = null);
    }
}