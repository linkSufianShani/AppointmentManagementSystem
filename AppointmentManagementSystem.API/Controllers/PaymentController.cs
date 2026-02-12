// AppointmentManagementSystem.API/Controllers/PaymentController.cs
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
    public class PaymentController : ControllerBase
    {
        private readonly IPaymentService _paymentService;

        public PaymentController(IPaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        [HttpPost("process")]
        public async Task<IActionResult> ProcessPayment([FromBody] PaymentRequest request)
        {
            var response = await _paymentService.ProcessPaymentAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPost("verify")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> VerifyPayment([FromBody] VerifyPaymentRequest request)
        {
            var response = await _paymentService.VerifyPaymentAsync(request.TransactionId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("status/{appointmentId}")]
        public async Task<IActionResult> GetPaymentStatus(Guid appointmentId)
        {
            var response = await _paymentService.GetPaymentStatusAsync(appointmentId);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }

        [HttpPost("refund/{appointmentId}")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> RefundPayment(Guid appointmentId, [FromBody] RefundRequest request)
        {
            var response = await _paymentService.RefundPaymentAsync(appointmentId, request.Reason);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("history/{userId}")]
        [Authorize]
        public async Task<IActionResult> GetPaymentHistory(Guid userId)
        {
            var response = await _paymentService.GetPaymentHistoryAsync(userId);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        public class VerifyPaymentRequest
        {
            public string TransactionId { get; set; }
        }

        public class RefundRequest
        {
            public string Reason { get; set; }
        }
    }
}