// AppointmentManagementSystem.API/Controllers/AppointmentsController.cs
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
    public class AppointmentsController : ControllerBase
    {
        private readonly IAppointmentService _appointmentService;

        public AppointmentsController(IAppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        [HttpPost]
        public async Task<IActionResult> CreateAppointment([FromBody] CreateAppointmentRequest request)
        {
            var userId = GetUserIdFromToken();
            if (userId == Guid.Empty)
                return Unauthorized();

            var response = await _appointmentService.CreateAppointmentAsync(request, userId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetAppointment(Guid id)
        {
            var response = await _appointmentService.GetAppointmentByIdAsync(id);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }

        [HttpGet("my-appointments")]
        public async Task<IActionResult> GetMyAppointments()
        {
            var userId = GetUserIdFromToken();
            if (userId == Guid.Empty)
                return Unauthorized();

            var response = await _appointmentService.GetUserAppointmentsAsync(userId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("available-slots")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAvailableSlots([FromQuery] SlotAvailabilityRequest request)
        {
            var response = await _appointmentService.GetAvailableSlotsAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> CancelAppointment(Guid id)
        {
            var userId = GetUserIdFromToken();
            if (userId == Guid.Empty)
                return Unauthorized();

            var response = await _appointmentService.CancelAppointmentAsync(id, userId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("confirm-payment")]
        public async Task<IActionResult> ConfirmPayment([FromBody] PaymentRequest request)
        {
            var response = await _appointmentService.ConfirmPaymentAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("by-cnic/{cnic}")]
        [Authorize(Roles = "SuperAdmin,TrainingCenter")]
        public async Task<IActionResult> GetAppointmentByCNIC(string cnic)
        {
            var response = await _appointmentService.GetAppointmentByCNICAsync(cnic);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }

        [HttpGet("center/{centerId}")]
        [Authorize(Roles = "TrainingCenter,SuperAdmin")]
        public async Task<IActionResult> GetCenterAppointments(Guid centerId, [FromQuery] DateTime date)
        {
            var response = await _appointmentService.GetCenterAppointmentsAsync(centerId, date);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("mark-attendance/{appointmentId}")]
        [Authorize(Roles = "TrainingCenter")]
        public async Task<IActionResult> MarkAttendance(Guid appointmentId, [FromBody] MarkAttendanceRequest request)
        {
            var response = await _appointmentService.MarkAttendanceAsync(appointmentId, request.IsPresent);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("mark-noshow/{appointmentId}")]
        [Authorize(Roles = "TrainingCenter,SuperAdmin")]
        public async Task<IActionResult> MarkAsNoShow(Guid appointmentId)
        {
            var response = await _appointmentService.MarkAsNoShowAsync(appointmentId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("reschedule")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> RescheduleAppointment([FromBody] RescheduleAppointmentRequest request)
        {
            var adminId = GetUserIdFromToken();
            if (adminId == Guid.Empty)
                return Unauthorized();

            var response = await _appointmentService.RescheduleAppointmentAsync(request, adminId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("release-expired-slots")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> ReleaseExpiredSlots()
        {
            var response = await _appointmentService.ReleaseExpiredSlotsAsync();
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

        public class MarkAttendanceRequest
        {
            public bool IsPresent { get; set; }
        }
    }
}