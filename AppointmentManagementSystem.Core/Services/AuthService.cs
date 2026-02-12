// AppointmentManagementSystem.Core/Services/AuthService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IConfiguration _configuration;
        private readonly ISMSService _smsService;
        private readonly IAuditService _auditService;

        public AuthService(IUnitOfWork unitOfWork, IConfiguration configuration, ISMSService smsService, IAuditService auditService)
        {
            _unitOfWork = unitOfWork;
            _configuration = configuration;
            _smsService = smsService;
            _auditService = auditService;
        }

        public async Task<ApiResponse<AuthResponse>> RegisterAsync(RegisterRequest request)
        {
            try
            {
                // Check if CNIC already exists
                if (await _unitOfWork.Users.CNICExistsAsync(request.CNIC))
                    return ApiResponse<AuthResponse>.ErrorResponse("CNIC already registered");

                // Check if phone number already exists
                if (await _unitOfWork.Users.PhoneNumberExistsAsync(request.PhoneNumber))
                    return ApiResponse<AuthResponse>.ErrorResponse("Phone number already registered");

                // Create new user
                var user = new User
                {
                    Id = Guid.NewGuid(),
                    CNIC = request.CNIC,
                    FullName = request.FullName,
                    PhoneNumber = request.PhoneNumber,
                    Email = request.Email,
                    RoleId = request.RoleId,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.Users.AddAsync(user);
                await _unitOfWork.CompleteAsync();

                // Generate OTP
                var otp = GenerateOTP();
                await _unitOfWork.Users.UpdateOTPAsync(user.Id, otp, DateTime.UtcNow.AddMinutes(5));

                // Send OTP via SMS
                await _smsService.SendOTPAsync(user.PhoneNumber, otp);

                // Log audit
                await _auditService.LogActionAsync(user.Id, "User Registered", "User", user.Id, null, $"New user registered with CNIC: {user.CNIC}");

                return ApiResponse<AuthResponse>.SuccessResponse(null, "Registration successful. OTP sent to your phone.");
            }
            catch (Exception ex)
            {
                return ApiResponse<AuthResponse>.ErrorResponse($"Registration failed: {ex.Message}");
            }
        }

        public async Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request)
        {
            try
            {
                // Find user by phone number
                var user = await _unitOfWork.Users.GetByPhoneNumberAsync(request.PhoneNumber);
                if (user == null || !user.IsActive)
                    return ApiResponse<AuthResponse>.ErrorResponse("User not found or inactive");

                // Verify OTP
                if (user.OTP != request.OTP || user.OTPExpiry < DateTime.UtcNow)
                    return ApiResponse<AuthResponse>.ErrorResponse("Invalid or expired OTP");

                // Clear OTP after successful login
                user.OTP = null;
                user.OTPExpiry = null;
                user.LastLogin = DateTime.UtcNow;
                await _unitOfWork.Users.UpdateAsync(user);

                // Generate JWT token
                var token = GenerateJwtToken(user);

                // Create response
                var authResponse = new AuthResponse
                {
                    Token = token,
                    Expiration = DateTime.UtcNow.AddHours(8),
                    User = new UserDto
                    {
                        Id = user.Id,
                        CNIC = user.CNIC,
                        FullName = user.FullName,
                        PhoneNumber = user.PhoneNumber,
                        Email = user.Email,
                        RoleId = user.RoleId,
                        RoleName = ((Enums.UserRole)user.RoleId).ToString()
                    }
                };

                // Log audit
                await _auditService.LogActionAsync(user.Id, "User Logged In", "User", user.Id);

                return ApiResponse<AuthResponse>.SuccessResponse(authResponse, "Login successful");
            }
            catch (Exception ex)
            {
                return ApiResponse<AuthResponse>.ErrorResponse($"Login failed: {ex.Message}");
            }
        }

        public async Task<ApiResponse<string>> SendOTPAsync(SendOTPRequest request)
        {
            try
            {
                var user = await _unitOfWork.Users.GetByPhoneNumberAsync(request.PhoneNumber);
                if (user == null || !user.IsActive)
                    return ApiResponse<string>.ErrorResponse("User not found");

                // Generate OTP
                var otp = GenerateOTP();
                await _unitOfWork.Users.UpdateOTPAsync(user.Id, otp, DateTime.UtcNow.AddMinutes(5));

                // Send OTP via SMS
                await _smsService.SendOTPAsync(user.PhoneNumber, otp);

                // Log audit
                await _auditService.LogActionAsync(user.Id, "OTP Sent", "User", user.Id);

                return ApiResponse<string>.SuccessResponse(otp, "OTP sent successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<string>.ErrorResponse($"Failed to send OTP: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> VerifyOTPAsync(string phoneNumber, string otp)
        {
            try
            {
                var user = await _unitOfWork.Users.GetByPhoneNumberAsync(phoneNumber);
                if (user == null)
                    return ApiResponse<bool>.ErrorResponse("User not found");

                if (user.OTP != otp || user.OTPExpiry < DateTime.UtcNow)
                    return ApiResponse<bool>.ErrorResponse("Invalid or expired OTP");

                return ApiResponse<bool>.SuccessResponse(true, "OTP verified successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"OTP verification failed: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> LogoutAsync(string token)
        {
            try
            {
                // In a real implementation, you might blacklist the token
                // For simplicity, we'll just log the action
                await Task.CompletedTask;
                return ApiResponse<bool>.SuccessResponse(true, "Logout successful");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Logout failed: {ex.Message}");
            }
        }

        public async Task<ApiResponse<UserDto>> GetUserByIdAsync(Guid userId)
        {
            try
            {
                var user = await _unitOfWork.Users.GetByIdAsync(userId);
                if (user == null || !user.IsActive)
                    return ApiResponse<UserDto>.ErrorResponse("User not found");

                var userDto = new UserDto
                {
                    Id = user.Id,
                    CNIC = user.CNIC,
                    FullName = user.FullName,
                    PhoneNumber = user.PhoneNumber,
                    Email = user.Email,
                    RoleId = user.RoleId,
                    RoleName = ((Enums.UserRole)user.RoleId).ToString()
                };

                return ApiResponse<UserDto>.SuccessResponse(userDto, "User retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<UserDto>.ErrorResponse($"Failed to get user: {ex.Message}");
            }
        }

        private string GenerateOTP()
        {
            var random = new Random();
            return random.Next(100000, 999999).ToString();
        }

        private string GenerateJwtToken(User user)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_configuration["Jwt:Secret"]);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.FullName),
                    new Claim(ClaimTypes.Role, ((Enums.UserRole)user.RoleId).ToString()),
                    new Claim("CNIC", user.CNIC),
                    new Claim("PhoneNumber", user.PhoneNumber)
                }),
                Expires = DateTime.UtcNow.AddHours(8),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature),
                Issuer = _configuration["Jwt:Issuer"],
                Audience = _configuration["Jwt:Audience"]
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
        // Add these methods to your existing AuthService.cs
        public async Task<ApiResponse<UserDto>> GetProfileAsync(Guid userId)
        {
            try
            {
                var user = await _unitOfWork.Users.GetByIdAsync(userId);
                if (user == null || !user.IsActive)
                    return ApiResponse<UserDto>.ErrorResponse("User not found");

                var userDto = new UserDto
                {
                    Id = user.Id,
                    CNIC = user.CNIC,
                    FullName = user.FullName,
                    PhoneNumber = user.PhoneNumber,
                    Email = user.Email,
                    RoleId = user.RoleId,
                    RoleName = ((Enums.UserRole)user.RoleId).ToString()
                };

                // Log audit
                await _auditService.LogActionAsync(userId, "Profile Retrieved", "User", userId);

                return ApiResponse<UserDto>.SuccessResponse(userDto, "Profile retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<UserDto>.ErrorResponse($"Failed to get profile: {ex.Message}");
            }
        }

        public async Task<ApiResponse<AuthResponse>> LoginWithOTPAsync(LoginWithOTPRequest request)
        {
            try
            {
                // Find user by phone number
                var user = await _unitOfWork.Users.GetByPhoneNumberAsync(request.PhoneNumber);
                if (user == null || !user.IsActive)
                    return ApiResponse<AuthResponse>.ErrorResponse("User not found or inactive");

                // Verify OTP
                if (user.OTP != request.OTP || user.OTPExpiry < DateTime.UtcNow)
                    return ApiResponse<AuthResponse>.ErrorResponse("Invalid or expired OTP");

                // Clear OTP after successful login
                user.OTP = null;
                user.OTPExpiry = null;
                user.LastLogin = DateTime.UtcNow;
                await _unitOfWork.Users.UpdateAsync(user);

                // Generate JWT token
                var token = GenerateJwtToken(user);

                // Create response
                var authResponse = new AuthResponse
                {
                    Token = token,
                    Expiration = DateTime.UtcNow.AddHours(8),
                    User = new UserDto
                    {
                        Id = user.Id,
                        CNIC = user.CNIC,
                        FullName = user.FullName,
                        PhoneNumber = user.PhoneNumber,
                        Email = user.Email,
                        RoleId = user.RoleId,
                        RoleName = ((Enums.UserRole)user.RoleId).ToString()
                    }
                };

                // Log audit
                await _auditService.LogActionAsync(user.Id, "User Logged In with OTP", "User", user.Id);

                return ApiResponse<AuthResponse>.SuccessResponse(authResponse, "Login successful");
            }
            catch (Exception ex)
            {
                return ApiResponse<AuthResponse>.ErrorResponse($"Login failed: {ex.Message}");
            }
        }
    }
}