// AppointmentManagementSystem.API/Controllers/OEPController.cs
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
    public class OEPController : ControllerBase
    {
        private readonly IOEPService _oepService;

        public OEPController(IOEPService oepService)
        {
            _oepService = oepService;
        }

        [HttpPost("register")]
        [Authorize(Roles = "OEP")]
        public async Task<IActionResult> RegisterOEP([FromBody] OEPDto request)
        {
            var userId = GetUserIdFromToken();
            if (userId == Guid.Empty)
                return Unauthorized();

            var response = await _oepService.RegisterOEPAsync(request, userId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "OEP,SuperAdmin")]
        public async Task<IActionResult> UpdateOEP(Guid id, [FromBody] OEPDto request)
        {
            var response = await _oepService.UpdateOEPAsync(id, request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("bulk-upload")]
        [Authorize(Roles = "OEP")]
        public async Task<IActionResult> BulkUploadCandidates([FromBody] BulkUploadRequest request)
        {
            var response = await _oepService.BulkUploadCandidatesAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("bulk-book")]
        [Authorize(Roles = "OEP")]
        public async Task<IActionResult> BulkBookAppointments([FromBody] BulkBookRequest request)
        {
            var response = await _oepService.BulkBookAppointmentsAsync(request.CandidateIds, request.PreferredDate);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("dashboard/{id}")]
        [Authorize(Roles = "OEP,SuperAdmin")]
        public async Task<IActionResult> GetOEPDashboard(Guid id, [FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
        {
            var response = await _oepService.GetOEPDashboardAsync(id, fromDate, toDate);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("{id}/candidates")]
        [Authorize(Roles = "OEP,SuperAdmin")]
        public async Task<IActionResult> GetOEPCandidates(Guid id, [FromQuery] string status = null)
        {
            var response = await _oepService.GetOEPCandidatesAsync(id, status);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("{id}/certificates")]
        [Authorize(Roles = "OEP,SuperAdmin")]
        public async Task<IActionResult> GetOEPCertificates(Guid id)
        {
            var response = await _oepService.GetOEPCertificatesAsync(id);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "OEP,SuperAdmin,Ministry")]
        public async Task<IActionResult> GetOEP(Guid id)
        {
            var response = await _oepService.GetOEPByIdAsync(id);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }

        [HttpGet("active")]
        [Authorize(Roles = "SuperAdmin,Ministry")]
        public async Task<IActionResult> GetActiveOEPs()
        {
            // This would call a repository method to get active OEPs
            // Implementation depends on your repository structure
            return Ok(new { Message = "Endpoint not fully implemented" });
        }

        [HttpGet("{id}/monthly-reports/{year}")]
        [Authorize(Roles = "OEP,SuperAdmin")]
        public async Task<IActionResult> GetMonthlyReports(Guid id, int year)
        {
            var response = await _oepService.GetMonthlyReportsAsync(id, year);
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

        public class BulkBookRequest
        {
            public List<Guid> CandidateIds { get; set; }
            public DateTime PreferredDate { get; set; }
        }
    }
}