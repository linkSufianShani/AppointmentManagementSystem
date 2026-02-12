// AppointmentManagementSystem.API/Controllers/TrainingController.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TrainingController : ControllerBase
    {
        private readonly ITrainingService _trainingService;

        public TrainingController(ITrainingService trainingService)
        {
            _trainingService = trainingService;
        }

        [HttpPost("modules")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> CreateModule([FromBody] TrainingModuleDto request)
        {
            var adminId = GetUserIdFromToken();
            if (adminId == Guid.Empty)
                return Unauthorized();

            var response = await _trainingService.CreateModuleAsync(request, adminId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPut("modules/{id}")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> UpdateModule(Guid id, [FromBody] TrainingModuleDto request)
        {
            var response = await _trainingService.UpdateModuleAsync(id, request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("modules")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllModules()
        {
            var response = await _trainingService.GetAllModulesAsync();
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("modules/appointment/{appointmentId}")]
        [Authorize]
        public async Task<IActionResult> GetModulesByAppointment(Guid appointmentId)
        {
            var response = await _trainingService.GetModulesByAppointmentAsync(appointmentId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("progress")]
        [Authorize(Roles = "Citizen")]
        public async Task<IActionResult> UpdateTrainingProgress([FromBody] TrainingProgressRequest request)
        {
            var response = await _trainingService.UpdateTrainingProgressAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("assessment")]
        [Authorize(Roles = "Citizen")]
        public async Task<IActionResult> SubmitAssessment([FromBody] AssessmentRequest request)
        {
            var response = await _trainingService.SubmitAssessmentAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("complete/{appointmentId}")]
        [Authorize(Roles = "TrainingCenter,SuperAdmin")]
        public async Task<IActionResult> MarkTrainingComplete(Guid appointmentId)
        {
            var response = await _trainingService.MarkTrainingCompleteAsync(appointmentId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("progress/{appointmentId}")]
        [Authorize]
        public async Task<IActionResult> GetTrainingProgress(Guid appointmentId)
        {
            var response = await _trainingService.GetTrainingProgressAsync(appointmentId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("check-completion/{appointmentId}")]
        [Authorize]
        public async Task<IActionResult> CheckTrainingCompletion(Guid appointmentId)
        {
            var response = await _trainingService.CheckTrainingCompletionAsync(appointmentId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("user-progress/{userId}")]
        [Authorize(Roles = "Citizen,SuperAdmin")]
        public async Task<IActionResult> GetUserTrainingProgress(Guid userId)
        {
            var response = await _trainingService.GetUserTrainingProgressAsync(userId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        private Guid GetUserIdFromToken()
        {
            var userIdClaim = User.FindFirst("nameid")?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Guid.Empty;

            return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
        }
    }
}