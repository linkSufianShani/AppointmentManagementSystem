// AppointmentManagementSystem.API/Controllers/BiometricController.cs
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
    [Authorize]
    public class BiometricController : ControllerBase
    {
        private readonly IBiometricService _biometricService;

        public BiometricController(IBiometricService biometricService)
        {
            _biometricService = biometricService;
        }

        [HttpPost("first/{appointmentId}")]
        [Authorize(Roles = "TrainingCenter")]
        public async Task<IActionResult> RecordFirstBiometric(Guid appointmentId, [FromBody] RecordBiometricRequest request)
        {
            var response = await _biometricService.RecordFirstBiometricAsync(appointmentId, request.DeviceId, request.Location);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("second/{appointmentId}")]
        [Authorize(Roles = "TrainingCenter")]
        public async Task<IActionResult> RecordSecondBiometric(Guid appointmentId, [FromBody] RecordBiometricRequest request)
        {
            var response = await _biometricService.RecordSecondBiometricAsync(appointmentId, request.DeviceId, request.Location);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("verify-nadra/{appointmentId}")]
        [Authorize(Roles = "TrainingCenter,SuperAdmin")]
        public async Task<IActionResult> VerifyBiometricWithNADRA(Guid appointmentId, [FromBody] VerifyBiometricRequest request)
        {
            var response = await _biometricService.VerifyBiometricWithNADRAAsync(appointmentId, request.BiometricData);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("{appointmentId}/{biometricType}")]
        [Authorize(Roles = "TrainingCenter,SuperAdmin,Ministry")]
        public async Task<IActionResult> GetBiometricLog(Guid appointmentId, string biometricType)
        {
            var response = await _biometricService.GetBiometricLogAsync(appointmentId, biometricType);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }

        [HttpGet("{appointmentId}")]
        [Authorize(Roles = "TrainingCenter,SuperAdmin,Ministry")]
        public async Task<IActionResult> GetAppointmentBiometrics(Guid appointmentId)
        {
            var response = await _biometricService.GetAppointmentBiometricsAsync(appointmentId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("validate-time/{appointmentId}")]
        [Authorize(Roles = "TrainingCenter")]
        public async Task<IActionResult> ValidateBiometricTime(Guid appointmentId, [FromBody] ValidateBiometricTimeRequest request)
        {
            var response = await _biometricService.ValidateBiometricTimeAsync(appointmentId, request.BiometricType);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        public class RecordBiometricRequest
        {
            public string DeviceId { get; set; }
            public string Location { get; set; }
        }

        public class VerifyBiometricRequest
        {
            public string BiometricData { get; set; }
        }

        public class ValidateBiometricTimeRequest
        {
            public string BiometricType { get; set; }
        }
    }
}