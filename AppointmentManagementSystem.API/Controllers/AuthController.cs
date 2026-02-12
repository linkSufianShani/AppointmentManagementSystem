// AppointmentManagementSystem.API/Controllers/AuthController.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            var response = await _authService.RegisterAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var response = await _authService.LoginAsync(request);
            if (!response.Success)
                return Unauthorized(response);

            return Ok(response);
        }

        [HttpPost("send-otp")]
        public async Task<IActionResult> SendOTP([FromBody] SendOTPRequest request)
        {
            var response = await _authService.SendOTPAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        [HttpPost("login-with-otp")]
        public async Task<IActionResult> LoginWithOTP([FromBody] LoginWithOTPRequest request)
        {
            var result = await _authService.LoginWithOTPAsync(request);
            return Ok(result);
        }

        [HttpGet("profile/{userId}")]
        [Authorize]
        public async Task<IActionResult> GetProfile(Guid userId)
        {
            var result = await _authService.GetProfileAsync(userId);
            return Ok(result);
        }

        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOTP([FromBody] VerifyOTPRequest request)
        {
            var response = await _authService.VerifyOTPAsync(request.PhoneNumber, request.OTP);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
            var response = await _authService.LogoutAsync(token);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [Authorize]
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            var userId = GetUserIdFromToken();
            if (userId == Guid.Empty)
                return Unauthorized();

            var response = await _authService.GetUserByIdAsync(userId);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }

        private Guid GetUserIdFromToken()
        {
            var userIdClaim = User.FindFirst("nameid")?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Guid.Empty;

            return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
        }

        public class VerifyOTPRequest
        {
            public string PhoneNumber { get; set; }
            public string OTP { get; set; }
        }
    }
}