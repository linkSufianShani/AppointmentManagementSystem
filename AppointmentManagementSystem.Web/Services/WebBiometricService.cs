// AppointmentManagementSystem.Web/Services/WebBiometricService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;

namespace AppointmentManagementSystem.Web.Services
{
    public class WebBiometricService : IBiometricService
    {
        private readonly IApiClientService _apiClient;

        public WebBiometricService(IApiClientService apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<ApiResponse<BiometricLogDto>> RecordFirstBiometricAsync(Guid appointmentId, string deviceId, string location)
        {
            return await _apiClient.PostAsync<BiometricLogDto>($"/api/biometric/first/{appointmentId}", new { deviceId, location });
        }

        public async Task<ApiResponse<BiometricLogDto>> RecordSecondBiometricAsync(Guid appointmentId, string deviceId, string location)
        {
            return await _apiClient.PostAsync<BiometricLogDto>($"/api/biometric/second/{appointmentId}", new { deviceId, location });
        }

        public async Task<ApiResponse<bool>> VerifyBiometricWithNADRAAsync(Guid appointmentId, string biometricData)
        {
            return await _apiClient.PostAsync<bool>($"/api/biometric/verify-nadra/{appointmentId}", new { biometricData });
        }

        public async Task<ApiResponse<BiometricLogDto>> GetBiometricLogAsync(Guid appointmentId, string biometricType)
        {
            return await _apiClient.GetAsync<BiometricLogDto>($"/api/biometric/{appointmentId}/{biometricType}");
        }

        public async Task<ApiResponse<IEnumerable<BiometricLogDto>>> GetAppointmentBiometricsAsync(Guid appointmentId)
        {
            var response = await _apiClient.GetAsync<List<BiometricLogDto>>($"/api/biometric/{appointmentId}");
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<BiometricLogDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<BiometricLogDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<bool>> ValidateBiometricTimeAsync(Guid appointmentId, string biometricType)
        {
            return await _apiClient.PostAsync<bool>($"/api/biometric/validate-time/{appointmentId}", new { biometricType });
        }
    }
}