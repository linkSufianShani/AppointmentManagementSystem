// AppointmentManagementSystem.Web/Services/WebTrainingService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;

namespace AppointmentManagementSystem.Web.Services
{
    public class WebTrainingService : ITrainingService
    {
        private readonly IApiClientService _apiClient;

        public WebTrainingService(IApiClientService apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<ApiResponse<TrainingModuleDto>> CreateModuleAsync(TrainingModuleDto request, Guid adminId)
        {
            return await _apiClient.PostAsync<TrainingModuleDto>("/api/trainingmodule", request);
        }

        public async Task<ApiResponse<TrainingModuleDto>> UpdateModuleAsync(Guid moduleId, TrainingModuleDto request)
        {
            return await _apiClient.PutAsync<TrainingModuleDto>($"/api/trainingmodule/{moduleId}", request);
        }

        public async Task<ApiResponse<IEnumerable<TrainingModuleDto>>> GetAllModulesAsync()
        {
            var response = await _apiClient.GetAsync<List<TrainingModuleDto>>("/api/trainingmodule");
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<TrainingModuleDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<TrainingModuleDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<IEnumerable<TrainingModuleDto>>> GetModulesByAppointmentAsync(Guid appointmentId)
        {
            var response = await _apiClient.GetAsync<List<TrainingModuleDto>>($"/api/trainingmodule/appointment/{appointmentId}");
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<TrainingModuleDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<TrainingModuleDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<bool>> UpdateTrainingProgressAsync(TrainingProgressRequest request)
        {
            return await _apiClient.PostAsync<bool>("/api/trainingmodule/progress", request);
        }

        public async Task<ApiResponse<AssessmentResultDto>> SubmitAssessmentAsync(AssessmentRequest request)
        {
            return await _apiClient.PostAsync<AssessmentResultDto>("/api/trainingmodule/assessment", request);
        }

        public async Task<ApiResponse<bool>> MarkTrainingCompleteAsync(Guid appointmentId)
        {
            return await _apiClient.PostAsync<bool>($"/api/trainingmodule/complete/{appointmentId}", null);
        }

        public async Task<ApiResponse<decimal>> GetTrainingProgressAsync(Guid appointmentId)
        {
            return await _apiClient.GetAsync<decimal>($"/api/trainingmodule/progress/{appointmentId}");
        }

        public async Task<ApiResponse<bool>> CheckTrainingCompletionAsync(Guid appointmentId)
        {
            return await _apiClient.GetAsync<bool>($"/api/trainingmodule/check-completion/{appointmentId}");
        }

        public async Task<ApiResponse<IEnumerable<TrainingProgress>>> GetUserTrainingProgressAsync(Guid userId)
        {
            var response = await _apiClient.GetAsync<List<TrainingProgress>>($"/api/trainingmodule/user-progress/{userId}");
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<TrainingProgress>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<TrainingProgress>>.ErrorResponse(response.Message);
        }
    }
}