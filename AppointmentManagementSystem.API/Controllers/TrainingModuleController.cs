// AppointmentManagementSystem.API/Controllers/TrainingModuleController.cs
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
    public class TrainingModuleController : ControllerBase
    {
        private readonly ITrainingService _trainingService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditService _auditService;

        public TrainingModuleController(
            ITrainingService trainingService,
            IUnitOfWork unitOfWork,
            IAuditService auditService)
        {
            _trainingService = trainingService;
            _unitOfWork = unitOfWork;
            _auditService = auditService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllModules()
        {
            var response = await _trainingService.GetAllModulesAsync();
            return Ok(response);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetModule(Guid id)
        {
            // Implementation depends on your service
            return Ok();
        }

        [HttpGet("appointment/{appointmentId}")]
        public async Task<IActionResult> GetModulesByAppointment(Guid appointmentId)
        {
            var response = await _trainingService.GetModulesByAppointmentAsync(appointmentId);
            return Ok(response);
        }

        [HttpPost]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> CreateModule([FromBody] TrainingModuleDto request)
        {
            var adminId = GetUserIdFromToken();
            var response = await _trainingService.CreateModuleAsync(request, adminId);

            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> UpdateModule(Guid id, [FromBody] TrainingModuleDto request)
        {
            var response = await _trainingService.UpdateModuleAsync(id, request);

            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> DeleteModule(Guid id)
        {
            // Soft delete implementation
            var module = await _unitOfWork.TrainingModules.GetByIdAsync(id);
            if (module == null)
                return NotFound("Module not found");

            module.IsActive = false;
            await _unitOfWork.TrainingModules.UpdateAsync(module);
            await _unitOfWork.CompleteAsync();

            await _auditService.LogActionAsync(
                GetUserIdFromToken(),
                "Module Deleted",
                "TrainingModule",
                id,
                null,
                $"Module {module.ModuleCode} deleted");

            return Ok(new { Success = true, Message = "Module deleted successfully" });
        }

        [HttpPost("{id}/upload")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> UploadContent(Guid id, [FromForm] UploadContentRequest request)
        {
            // Implementation depends on your file upload service
            return Ok();
        }

        [HttpGet("questions")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAssessmentQuestions([FromQuery] int count = 10)
        {
            // Implementation depends on your question bank
            return Ok();
        }

        [HttpPost("progress")]
        [Authorize(Roles = "Citizen")]
        public async Task<IActionResult> UpdateProgress([FromBody] TrainingProgressRequest request)
        {
            var response = await _trainingService.UpdateTrainingProgressAsync(request);

            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("progress/{appointmentId}")]
        public async Task<IActionResult> GetProgress(Guid appointmentId)
        {
            var response = await _trainingService.GetTrainingProgressAsync(appointmentId);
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

        [HttpGet("check-completion/{appointmentId}")]
        public async Task<IActionResult> CheckCompletion(Guid appointmentId)
        {
            var response = await _trainingService.CheckTrainingCompletionAsync(appointmentId);
            return Ok(response);
        }

        [HttpPost("complete/{appointmentId}")]
        [Authorize(Roles = "TrainingCenter,SuperAdmin")]
        public async Task<IActionResult> MarkComplete(Guid appointmentId)
        {
            var response = await _trainingService.MarkTrainingCompleteAsync(appointmentId);

            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        private Guid GetUserIdFromToken()
        {
            var userIdClaim = User.FindFirst("nameid")?.Value;
            return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
        }

        public class UploadContentRequest
        {
            public string ContentType { get; set; }
            public IFormFile File { get; set; }
        }
    }
}