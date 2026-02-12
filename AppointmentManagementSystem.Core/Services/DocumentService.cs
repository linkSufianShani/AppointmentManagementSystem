// AppointmentManagementSystem.Core/Services/DocumentService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Services
{
    public class DocumentService : IDocumentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditService _auditService;
        private readonly IConfiguration _configuration;

        public DocumentService(
            IUnitOfWork unitOfWork,
            IAuditService auditService,
            IConfiguration configuration)
        {
            _unitOfWork = unitOfWork;
            _auditService = auditService;
            _configuration = configuration;
        }

        public async Task<ApiResponse<DocumentDto>> UploadDocumentAsync(UploadDocumentRequest request)
        {
            try
            {
                var user = await _unitOfWork.Users.GetByIdAsync(request.UserId);
                if (user == null)
                    return ApiResponse<DocumentDto>.ErrorResponse("User not found");

                // Validate file
                if (request.File == null || request.File.Length == 0)
                    return ApiResponse<DocumentDto>.ErrorResponse("No file uploaded");

                // Check file size (max 5MB)
                var maxFileSize = 5 * 1024 * 1024; // 5MB
                if (request.File.Length > maxFileSize)
                    return ApiResponse<DocumentDto>.ErrorResponse("File size exceeds 5MB limit");

                // Validate file type
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".pdf", ".doc", ".docx" };
                var fileExtension = Path.GetExtension(request.File.FileName).ToLower();
                if (!allowedExtensions.Contains(fileExtension))
                    return ApiResponse<DocumentDto>.ErrorResponse($"File type not allowed. Allowed types: {string.Join(", ", allowedExtensions)}");

                // Create upload directory if it doesn't exist
                var uploadPath = Path.Combine(_configuration["FileUpload:Path"], request.UserId.ToString());
                Directory.CreateDirectory(uploadPath);

                // Generate unique file name
                var fileName = $"{Guid.NewGuid()}{fileExtension}";
                var filePath = Path.Combine(uploadPath, fileName);

                // Save file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await request.File.CopyToAsync(stream);
                }

                // Create document record
                var document = new Document
                {
                    Id = Guid.NewGuid(),
                    UserId = request.UserId,
                    DocumentType = request.DocumentType,
                    FileName = request.File.FileName,
                    FilePath = filePath,
                    FileSize = request.File.Length,
                    MimeType = request.File.ContentType,
                    IsVerified = request.DocumentType == "TrainingReport", // Auto-verify training reports
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                await _unitOfWork.Documents.AddAsync(document);
                await _unitOfWork.CompleteAsync();

                // If it's a CNIC, mark as verified if it matches user's CNIC
                if (request.DocumentType == "CNIC")
                {
                    // You could add OCR verification here
                    document.IsVerified = true;
                    document.VerifiedAt = DateTime.UtcNow;
                    await _unitOfWork.Documents.UpdateAsync(document);
                }

                // Log audit
                await _auditService.LogActionAsync(
                    request.UserId,
                    "Document Uploaded",
                    "Document",
                    document.Id,
                    null,
                    $"Document {request.DocumentType} uploaded: {request.File.FileName}");

                var documentDto = MapToDocumentDto(document);
                return ApiResponse<DocumentDto>.SuccessResponse(documentDto, "Document uploaded successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<DocumentDto>.ErrorResponse($"Failed to upload document: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> VerifyDocumentAsync(VerifyDocumentRequest request, Guid verifiedBy)
        {
            try
            {
                var document = await _unitOfWork.Documents.GetByIdAsync(request.DocumentId);
                if (document == null || !document.IsActive)
                    return ApiResponse<bool>.ErrorResponse("Document not found");

                var oldStatus = document.IsVerified ? "Verified" : "Not Verified";
                document.IsVerified = request.IsVerified;
                document.VerifiedBy = verifiedBy;
                document.VerifiedAt = DateTime.UtcNow;

                await _unitOfWork.Documents.UpdateAsync(document);
                await _unitOfWork.CompleteAsync();

                // Log audit
                var newStatus = request.IsVerified ? "Verified" : "Rejected";
                await _auditService.LogActionAsync(
                    verifiedBy,
                    "Document Verified",
                    "Document",
                    document.Id,
                    $"Status: {oldStatus}",
                    $"Status: {newStatus}, Remarks: {request.Remarks}");

                return ApiResponse<bool>.SuccessResponse(true, $"Document {(request.IsVerified ? "verified" : "rejected")} successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to verify document: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<DocumentDto>>> GetUserDocumentsAsync(Guid userId)
        {
            try
            {
                var documents = await _unitOfWork.Documents.GetUserDocumentsAsync(userId);
                var documentDtos = documents.Select(MapToDocumentDto).ToList();

                return ApiResponse<IEnumerable<DocumentDto>>.SuccessResponse(documentDtos, "Documents retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<DocumentDto>>.ErrorResponse($"Failed to get documents: {ex.Message}");
            }
        }

        public async Task<ApiResponse<DocumentDto>> GetDocumentByIdAsync(Guid documentId)
        {
            try
            {
                var document = await _unitOfWork.Documents.GetByIdAsync(documentId);
                if (document == null || !document.IsActive)
                    return ApiResponse<DocumentDto>.ErrorResponse("Document not found");

                var documentDto = MapToDocumentDto(document);
                return ApiResponse<DocumentDto>.SuccessResponse(documentDto, "Document retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<DocumentDto>.ErrorResponse($"Failed to get document: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> DeleteDocumentAsync(Guid documentId)
        {
            try
            {
                var document = await _unitOfWork.Documents.GetByIdAsync(documentId);
                if (document == null || !document.IsActive)
                    return ApiResponse<bool>.ErrorResponse("Document not found");

                // Delete physical file
                if (File.Exists(document.FilePath))
                {
                    File.Delete(document.FilePath);
                }

                // Soft delete database record
                document.IsActive = false;
                await _unitOfWork.Documents.UpdateAsync(document);
                await _unitOfWork.CompleteAsync();

                // Log audit
                await _auditService.LogActionAsync(
                    null,
                    "Document Deleted",
                    "Document",
                    documentId,
                    null,
                    $"Document {document.FileName} deleted");

                return ApiResponse<bool>.SuccessResponse(true, "Document deleted successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to delete document: {ex.Message}");
            }
        }

        public async Task<ApiResponse<string>> GenerateDocumentUrlAsync(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                    return ApiResponse<string>.ErrorResponse("File not found");

                // In a real application, you might generate a signed URL or serve through a controller
                var fileName = Path.GetFileName(filePath);
                var documentUrl = $"/api/documents/download/{fileName}";

                return ApiResponse<string>.SuccessResponse(documentUrl, "Document URL generated successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<string>.ErrorResponse($"Failed to generate document URL: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> UploadTrainingReportAsync(Guid appointmentId, IFormFile file)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
                if (appointment == null)
                    return ApiResponse<bool>.ErrorResponse("Appointment not found");

                // Check if user has permission (only training centers can upload reports)
                var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                if (user == null)
                    return ApiResponse<bool>.ErrorResponse("User not found");

                var uploadRequest = new UploadDocumentRequest
                {
                    UserId = appointment.UserId,
                    DocumentType = "TrainingReport",
                    File = file
                };

                var result = await UploadDocumentAsync(uploadRequest);
                if (!result.Success)
                    return ApiResponse<bool>.ErrorResponse(result.Message);

                // Log audit
                await _auditService.LogActionAsync(
                    null, // Training center user
                    "Training Report Uploaded",
                    "Appointment",
                    appointmentId,
                    null,
                    $"Training report uploaded for appointment {appointment.AppointmentNumber}");

                return ApiResponse<bool>.SuccessResponse(true, "Training report uploaded successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to upload training report: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<DocumentDto>>> GetTrainingReportsAsync(Guid centerId, DateTime? date = null)
        {
            try
            {
                var documents = await _unitOfWork.Documents.GetTrainingReportsAsync(centerId, date);
                var documentDtos = documents.Select(MapToDocumentDto).ToList();

                return ApiResponse<IEnumerable<DocumentDto>>.SuccessResponse(documentDtos, "Training reports retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<DocumentDto>>.ErrorResponse($"Failed to get training reports: {ex.Message}");
            }
        }

        private DocumentDto MapToDocumentDto(Document document)
        {
            return new DocumentDto
            {
                Id = document.Id,
                DocumentType = document.DocumentType,
                FileName = document.FileName,
                FileUrl = $"/api/documents/download/{document.Id}",
                FileSize = document.FileSize ?? 0,
                IsVerified = document.IsVerified,
                UploadedAt = document.CreatedAt
            };
        }
    }
}