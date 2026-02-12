// AppointmentManagementSystem.Web/Services/WebDocumentService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.AspNetCore.Http;

namespace AppointmentManagementSystem.Web.Services
{
    public class WebDocumentService : IDocumentService
    {
        private readonly IApiClientService _apiClient;

        public WebDocumentService(IApiClientService apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<ApiResponse<DocumentDto>> UploadDocumentAsync(UploadDocumentRequest request)
        {
            return await _apiClient.PostAsync<DocumentDto>("/api/documents/upload", request);
        }

        public async Task<ApiResponse<bool>> VerifyDocumentAsync(VerifyDocumentRequest request, Guid verifiedBy)
        {
            return await _apiClient.PostAsync<bool>("/api/documents/verify", request);
        }

        public async Task<ApiResponse<IEnumerable<DocumentDto>>> GetUserDocumentsAsync(Guid userId)
        {
            var response = await _apiClient.GetAsync<List<DocumentDto>>($"/api/documents/user/{userId}");
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<DocumentDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<DocumentDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<DocumentDto>> GetDocumentByIdAsync(Guid documentId)
        {
            return await _apiClient.GetAsync<DocumentDto>($"/api/documents/{documentId}");
        }

        public async Task<ApiResponse<bool>> DeleteDocumentAsync(Guid documentId)
        {
            return await _apiClient.DeleteAsync<bool>($"/api/documents/{documentId}");
        }

        public async Task<ApiResponse<string>> GenerateDocumentUrlAsync(string filePath)
        {
            return await _apiClient.PostAsync<string>("/api/documents/generate-url", new { filePath });
        }

        public async Task<ApiResponse<bool>> UploadTrainingReportAsync(Guid appointmentId, IFormFile file)
        {
            // Note: This requires special multipart form handling in a real implementation
            return await _apiClient.PostAsync<bool>($"/api/documents/training-report/{appointmentId}", new { file });
        }

        public async Task<ApiResponse<IEnumerable<DocumentDto>>> GetTrainingReportsAsync(Guid centerId, DateTime? date = null)
        {
            var query = $"/api/documents/training-reports/{centerId}";
            if (date.HasValue)
                query += $"?date={date.Value:yyyy-MM-dd}";

            var response = await _apiClient.GetAsync<List<DocumentDto>>(query);
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<DocumentDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<DocumentDto>>.ErrorResponse(response.Message);
        }
    }
}