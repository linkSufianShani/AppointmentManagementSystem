// AppointmentManagementSystem.Web/Services/WebAuthService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;

namespace AppointmentManagementSystem.Web.Services
{
    public class WebAuthService : IAuthService
    {
        private readonly IApiClientService _apiClient;

        public WebAuthService(IApiClientService apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<ApiResponse<AuthResponse>> RegisterAsync(RegisterRequest request)
        {
            return await _apiClient.PostAsync<AuthResponse>("/api/auth/register", request);
        }

        public async Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request)
        {
            return await _apiClient.PostAsync<AuthResponse>("/api/auth/login", request);
        }

        public async Task<ApiResponse<string>> SendOTPAsync(SendOTPRequest request)
        {
            return await _apiClient.PostAsync<string>("/api/auth/send-otp", request);
        }

        public async Task<ApiResponse<bool>> VerifyOTPAsync(string phoneNumber, string otp)
        {
            return await _apiClient.PostAsync<bool>($"/api/auth/verify-otp/{phoneNumber}/{otp}", null);
        }

        public async Task<ApiResponse<bool>> LogoutAsync(string token)
        {
            return await _apiClient.PostAsync<bool>("/api/auth/logout", new { token });
        }

        public async Task<ApiResponse<UserDto>> GetUserByIdAsync(Guid userId)
        {
            return await _apiClient.GetAsync<UserDto>($"/api/auth/user/{userId}");
        }

        public async Task<ApiResponse<UserDto>> GetProfileAsync(Guid userId)
        {
            return await _apiClient.GetAsync<UserDto>($"/api/auth/profile/{userId}");
        }

        public async Task<ApiResponse<AuthResponse>> LoginWithOTPAsync(LoginWithOTPRequest request)
        {
            // Call the API endpoint for LoginWithOTP
            return await _apiClient.PostAsync<AuthResponse>("/api/auth/login-with-otp", request);
        }
    }
}