// AppointmentManagementSystem.Web/Services/WebTrainingCenterService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;

namespace AppointmentManagementSystem.Web.Services
{
    public class WebTrainingCenterService : ITrainingCenterService
    {
        private readonly IApiClientService _apiClient;

        public WebTrainingCenterService(IApiClientService apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<ApiResponse<TrainingCenterDto>> CreateCenterAsync(TrainingCenterDto request, Guid adminId)
        {
            return await _apiClient.PostAsync<TrainingCenterDto>("/api/trainingcenters", request);
        }

        public async Task<ApiResponse<TrainingCenterDto>> UpdateCenterAsync(Guid centerId, TrainingCenterDto request)
        {
            return await _apiClient.PutAsync<TrainingCenterDto>($"/api/trainingcenters/{centerId}", request);
        }

        public async Task<ApiResponse<bool>> ApproveCenterAsync(Guid centerId, Guid ministryId)
        {
            return await _apiClient.PostAsync<bool>($"/api/trainingcenters/approve/{centerId}", null);
        }

        public async Task<ApiResponse<bool>> DisableCenterAsync(Guid centerId, Guid ministryId, string reason)
        {
            return await _apiClient.PostAsync<bool>($"/api/trainingcenters/disable/{centerId}", new { reason });
        }

        public async Task<ApiResponse<IEnumerable<TrainingCenterDto>>> GetCentersByCityAsync(string city)
        {
            var response = await _apiClient.GetAsync<List<TrainingCenterDto>>($"/api/trainingcenters?city={city}");
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<TrainingCenterDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<TrainingCenterDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<IEnumerable<TrainingCenterDto>>> GetAllCentersAsync()
        {
            var response = await _apiClient.GetAsync<List<TrainingCenterDto>>("/api/trainingcenters");
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<TrainingCenterDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<TrainingCenterDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<CenterDashboardDto>> GetCenterDashboardAsync(Guid centerId)
        {
            var date = DateTime.Today;
            return await _apiClient.GetAsync<CenterDashboardDto>($"/api/trainingcenters/dashboard/{centerId}?date={date:yyyy-MM-dd}");
        }

        public async Task<ApiResponse<bool>> UpdateCenterAllocationAsync(CenterAllocationRequest request)
        {
            return await _apiClient.PostAsync<bool>("/api/trainingcenters/update-allocation", request);
        }

        public async Task<ApiResponse<IEnumerable<CenterPerformanceDto>>> GetCenterPerformanceAsync(string city = null, int? month = null, int? year = null)
        {
            var query = $"/api/trainingcenters/performance?";
            if (!string.IsNullOrEmpty(city)) query += $"city={city}&";
            if (month.HasValue) query += $"month={month}&";
            if (year.HasValue) query += $"year={year}";

            var response = await _apiClient.GetAsync<List<CenterPerformanceDto>>(query);
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<CenterPerformanceDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<CenterPerformanceDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<TrainingCenterDto>> GetCenterByIdAsync(Guid centerId)
        {
            return await _apiClient.GetAsync<TrainingCenterDto>($"/api/trainingcenters/{centerId}");
        }
    }
}