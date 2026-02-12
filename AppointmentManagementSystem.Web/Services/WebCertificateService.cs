// AppointmentManagementSystem.Web/Services/WebCertificateService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;

namespace AppointmentManagementSystem.Web.Services
{
    public class WebCertificateService : ICertificateService
    {
        private readonly IApiClientService _apiClient;

        public WebCertificateService(IApiClientService apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<ApiResponse<CertificateDto>> GenerateCertificateAsync(GenerateCertificateRequest request)
        {
            return await _apiClient.PostAsync<CertificateDto>("/api/certificates", request);
        }

        public async Task<ApiResponse<CertificateDto>> GetCertificateByIdAsync(Guid certificateId)
        {
            return await _apiClient.GetAsync<CertificateDto>($"/api/certificates/{certificateId}");
        }

        public async Task<ApiResponse<CertificateDto>> GetCertificateByNumberAsync(string certificateNumber)
        {
            return await _apiClient.GetAsync<CertificateDto>($"/api/certificates/number/{certificateNumber}");
        }

        public async Task<ApiResponse<VerifyCertificateResponse>> VerifyCertificateAsync(VerifyCertificateRequest request)
        {
            return await _apiClient.PostAsync<VerifyCertificateResponse>("/api/certificates/verify", request);
        }

        public async Task<ApiResponse<IEnumerable<CertificateDto>>> GetUserCertificatesAsync(Guid userId)
        {
            var response = await _apiClient.GetAsync<List<CertificateDto>>($"/api/certificates/user/{userId}");
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<CertificateDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<CertificateDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<IEnumerable<CertificateDto>>> GetCenterCertificatesAsync(Guid centerId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = $"/api/certificates/center/{centerId}";
            var parameters = new List<string>();

            if (fromDate.HasValue)
                parameters.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
            if (toDate.HasValue)
                parameters.Add($"toDate={toDate.Value:yyyy-MM-dd}");

            if (parameters.Any())
                query += "?" + string.Join("&", parameters);

            var response = await _apiClient.GetAsync<List<CertificateDto>>(query);
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<CertificateDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<CertificateDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<bool>> UpdateCertificateStatusAsync(Guid certificateId, int statusId, Guid verifiedBy)
        {
            return await _apiClient.PutAsync<bool>($"/api/certificates/status/{certificateId}", new { statusId });
        }

        public async Task<ApiResponse<byte[]>> DownloadCertificateAsync(Guid certificateId)
        {
            return await _apiClient.GetAsync<byte[]>($"/api/certificates/download/{certificateId}");
        }

        public async Task<ApiResponse<byte[]>> GenerateCertificatePDFAsync(CertificateDto certificate)
        {
            // Forward to API endpoint
            return await _apiClient.PostAsync<byte[]>("/api/certificates/generate-pdf", certificate);
        }

        Task<byte[]> ICertificateService.GenerateCertificatePDFAsync(CertificateDto certificate)
        {
            throw new NotImplementedException();
        }
    }
}