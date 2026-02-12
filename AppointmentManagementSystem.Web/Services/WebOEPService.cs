// AppointmentManagementSystem.Web/Services/WebOEPService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;

namespace AppointmentManagementSystem.Web.Services
{
    public class WebOEPService : IOEPService
    {
        private readonly IApiClientService _apiClient;

        public WebOEPService(IApiClientService apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<ApiResponse<OEPDto>> RegisterOEPAsync(OEPDto request, Guid userId)
        {
            return await _apiClient.PostAsync<OEPDto>("/api/oep/register", request);
        }

        public async Task<ApiResponse<OEPDto>> UpdateOEPAsync(Guid oepId, OEPDto request)
        {
            return await _apiClient.PutAsync<OEPDto>($"/api/oep/{oepId}", request);
        }

        public async Task<ApiResponse<bool>> BulkUploadCandidatesAsync(BulkUploadRequest request)
        {
            return await _apiClient.PostAsync<bool>("/api/oep/bulk-upload", request);
        }

        public async Task<ApiResponse<IEnumerable<AppointmentDto>>> BulkBookAppointmentsAsync(List<Guid> candidateIds, DateTime preferredDate)
        {
            var response = await _apiClient.PostAsync<List<AppointmentDto>>("/api/oep/bulk-book", new { candidateIds, preferredDate });
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<AppointmentDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<AppointmentDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<OEPDashboardDto>> GetOEPDashboardAsync(Guid oepId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = $"/api/oep/dashboard/{oepId}";
            var parameters = new List<string>();

            if (fromDate.HasValue)
                parameters.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
            if (toDate.HasValue)
                parameters.Add($"toDate={toDate.Value:yyyy-MM-dd}");

            if (parameters.Any())
                query += "?" + string.Join("&", parameters);

            return await _apiClient.GetAsync<OEPDashboardDto>(query);
        }

        public async Task<ApiResponse<IEnumerable<CandidateUploadDto>>> GetOEPCandidatesAsync(Guid oepId, string status = null)
        {
            var query = $"/api/oep/{oepId}/candidates";
            if (!string.IsNullOrEmpty(status))
                query += $"?status={status}";

            var response = await _apiClient.GetAsync<List<CandidateUploadDto>>(query);
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<CandidateUploadDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<CandidateUploadDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<IEnumerable<CertificateDto>>> GetOEPCertificatesAsync(Guid oepId)
        {
            var response = await _apiClient.GetAsync<List<CertificateDto>>($"/api/oep/{oepId}/certificates");
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<CertificateDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<CertificateDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<OEPDto>> GetOEPByIdAsync(Guid oepId)
        {
            return await _apiClient.GetAsync<OEPDto>($"/api/oep/{oepId}");
        }

        public async Task<ApiResponse<IEnumerable<MonthlyReportDto>>> GetMonthlyReportsAsync(Guid oepId, int year)
        {
            var response = await _apiClient.GetAsync<List<MonthlyReportDto>>($"/api/oep/{oepId}/monthly-reports/{year}");
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<MonthlyReportDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<MonthlyReportDto>>.ErrorResponse(response.Message);
        }
    }
}