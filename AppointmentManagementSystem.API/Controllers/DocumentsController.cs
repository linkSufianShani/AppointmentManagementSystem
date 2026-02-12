// AppointmentManagementSystem.API/Controllers/DocumentsController.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DocumentsController : ControllerBase
    {
        private readonly IDocumentService _documentService;

        public DocumentsController(IDocumentService documentService)
        {
            _documentService = documentService;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadDocument([FromForm] UploadDocumentRequest request)
        {
            var response = await _documentService.UploadDocumentAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("verify")]
        [Authorize(Roles = "SuperAdmin,Ministry")]
        public async Task<IActionResult> VerifyDocument([FromBody] VerifyDocumentRequest request)
        {
            var verifiedBy = GetUserIdFromToken();
            if (verifiedBy == Guid.Empty)
                return Unauthorized();

            var response = await _documentService.VerifyDocumentAsync(request, verifiedBy);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserDocuments(Guid userId)
        {
            var response = await _documentService.GetUserDocumentsAsync(userId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetDocument(Guid id)
        {
            var response = await _documentService.GetDocumentByIdAsync(id);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDocument(Guid id)
        {
            var response = await _documentService.DeleteDocumentAsync(id);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("training-report/{appointmentId}")]
        [Authorize(Roles = "TrainingCenter")]
        public async Task<IActionResult> UploadTrainingReport(Guid appointmentId, IFormFile file)
        {
            var response = await _documentService.UploadTrainingReportAsync(appointmentId, file);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("training-reports/{centerId}")]
        [Authorize(Roles = "TrainingCenter,SuperAdmin,Ministry")]
        public async Task<IActionResult> GetTrainingReports(Guid centerId, [FromQuery] DateTime? date = null)
        {
            var response = await _documentService.GetTrainingReportsAsync(centerId, date);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("download/{id}")]
        public async Task<IActionResult> DownloadDocument(Guid id)
        {
            var response = await _documentService.GetDocumentByIdAsync(id);
            if (!response.Success)
                return NotFound(response);

            // In a real implementation, you would read the file from storage
            // and return it as a FileStreamResult
            return Ok(new { Message = "Download endpoint - implement file streaming" });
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