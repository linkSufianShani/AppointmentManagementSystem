// AppointmentManagementSystem.Core/Interfaces/IAuthService.cs
using AppointmentManagementSystem.Core.DTOs;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{
    public interface IAuthService
    {
        Task<ApiResponse<AuthResponse>> RegisterAsync(RegisterRequest request);
        Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request);
        Task<ApiResponse<string>> SendOTPAsync(SendOTPRequest request);
        Task<ApiResponse<bool>> VerifyOTPAsync(string phoneNumber, string otp);
        Task<ApiResponse<bool>> LogoutAsync(string token);
        Task<ApiResponse<UserDto>> GetUserByIdAsync(Guid userId);
        Task<ApiResponse<UserDto>> GetProfileAsync(Guid userId);

        // Add LoginWithOTP method
        Task<ApiResponse<AuthResponse>> LoginWithOTPAsync(LoginWithOTPRequest request);
    }
}