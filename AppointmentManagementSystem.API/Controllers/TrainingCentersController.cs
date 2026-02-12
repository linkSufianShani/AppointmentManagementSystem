// AppointmentManagementSystem.API/Controllers/TrainingCentersController.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;
using AppointmentManagementSystem.Core.Services;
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
    public class TrainingCentersController : ControllerBase
    {
        private readonly ITrainingCenterService _trainingCenterService;

        public TrainingCentersController(ITrainingCenterService trainingCenterService)
        {
            _trainingCenterService = trainingCenterService;
        }

        [HttpPost]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> CreateCenter([FromBody] TrainingCenterDto request)
        {
            var adminId = GetUserIdFromToken();
            if (adminId == Guid.Empty)
                return Unauthorized();

            var response = await _trainingCenterService.CreateCenterAsync(request, adminId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "SuperAdmin,Ministry")]
        public async Task<IActionResult> UpdateCenter(Guid id, [FromBody] TrainingCenterDto request)
        {
            var response = await _trainingCenterService.UpdateCenterAsync(id, request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("approve/{id}")]
        [Authorize(Roles = "Ministry")]
        public async Task<IActionResult> ApproveCenter(Guid id)
        {
            var ministryId = GetUserIdFromToken();
            if (ministryId == Guid.Empty)
                return Unauthorized();

            var response = await _trainingCenterService.ApproveCenterAsync(id, ministryId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("disable/{id}")]
        [Authorize(Roles = "Ministry")]
        public async Task<IActionResult> DisableCenter(Guid id, [FromBody] DisableCenterRequest request)
        {
            var ministryId = GetUserIdFromToken();
            if (ministryId == Guid.Empty)
                return Unauthorized();

            var response = await _trainingCenterService.DisableCenterAsync(id, ministryId, request.Reason);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllCenters([FromQuery] string city = null)
        {
            ApiResponse<IEnumerable<TrainingCenterDto>> response;

            if (!string.IsNullOrEmpty(city))
                response = await _trainingCenterService.GetCentersByCityAsync(city);
            else
                response = await _trainingCenterService.GetAllCentersAsync();

            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetCenter(Guid id)
        {
            var response = await _trainingCenterService.GetCenterByIdAsync(id);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }

        [HttpGet("dashboard/{id}")]
        [Authorize(Roles = "TrainingCenter,SuperAdmin")]
        public async Task<IActionResult> GetCenterDashboard(Guid id, [FromQuery] DateTime date)
        {
            var response = await _trainingCenterService.GetCenterDashboardAsync(id);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("update-allocation")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> UpdateCenterAllocation([FromBody] CenterAllocationRequest request)
        {
            var response = await _trainingCenterService.UpdateCenterAllocationAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("performance")]
        [Authorize(Roles = "Ministry,SuperAdmin")]
        public async Task<IActionResult> GetCenterPerformance([FromQuery] string city = null, [FromQuery] int? month = null, [FromQuery] int? year = null)
        {
            var response = await _trainingCenterService.GetCenterPerformanceAsync(city, month, year);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("pending-approval")]
        [Authorize(Roles = "Ministry,SuperAdmin")]
        public async Task<IActionResult> GetPendingApprovalCenters()
        {
            // This would call a repository method to get centers pending approval
            // Implementation depends on your repository structure
            return Ok(new { Message = "Endpoint not fully implemented" });
        }

        private Guid GetUserIdFromToken()
        {
            var userIdClaim = User.FindFirst("nameid")?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Guid.Empty;

            return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
        }

        public class DisableCenterRequest
        {
            public string Reason { get; set; }
        }
    }
}