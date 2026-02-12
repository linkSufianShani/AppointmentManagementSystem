// AppointmentManagementSystem.API/Controllers/CertificatesController.cs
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
    public class CertificatesController : ControllerBase
    {
        private readonly ICertificateService _certificateService;

        public CertificatesController(ICertificateService certificateService)
        {
            _certificateService = certificateService;
        }

        [HttpPost]
        [Authorize(Roles = "SuperAdmin,TrainingCenter")]
        public async Task<IActionResult> GenerateCertificate([FromBody] GenerateCertificateRequest request)
        {
            var response = await _certificateService.GenerateCertificateAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetCertificate(Guid id)
        {
            var response = await _certificateService.GetCertificateByIdAsync(id);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }

        [HttpGet("number/{certificateNumber}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetCertificateByNumber(string certificateNumber)
        {
            var response = await _certificateService.GetCertificateByNumberAsync(certificateNumber);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }

        [HttpPost("verify")]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyCertificate([FromBody] VerifyCertificateRequest request)
        {
            var response = await _certificateService.VerifyCertificateAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("user/{userId}")]
        [Authorize]
        public async Task<IActionResult> GetUserCertificates(Guid userId)
        {
            var response = await _certificateService.GetUserCertificatesAsync(userId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("center/{centerId}")]
        [Authorize(Roles = "TrainingCenter,SuperAdmin,Ministry")]
        public async Task<IActionResult> GetCenterCertificates(Guid centerId, [FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
        {
            var response = await _certificateService.GetCenterCertificatesAsync(centerId, fromDate, toDate);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPut("status/{certificateId}")]
        [Authorize(Roles = "Ministry,SuperAdmin")]
        public async Task<IActionResult> UpdateCertificateStatus(Guid certificateId, [FromBody] UpdateCertificateStatusRequest request)
        {
            var verifiedBy = GetUserIdFromToken();
            if (verifiedBy == Guid.Empty)
                return Unauthorized();

            var response = await _certificateService.UpdateCertificateStatusAsync(certificateId, request.StatusId, verifiedBy);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("download/{certificateId}")]
        [Authorize]
        public async Task<IActionResult> DownloadCertificate(Guid certificateId)
        {
            var response = await _certificateService.DownloadCertificateAsync(certificateId);
            if (!response.Success)
                return BadRequest(response);

            return File(response.Data, "application/pdf", $"certificate_{certificateId}.pdf");
        }

        [HttpGet("search")]
        [Authorize(Roles = "SuperAdmin,Ministry")]
        public async Task<IActionResult> SearchCertificates([FromQuery] string searchTerm)
        {
            // This would call a repository method to search certificates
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

        public class UpdateCertificateStatusRequest
        {
            public int StatusId { get; set; }
        }
    }
}