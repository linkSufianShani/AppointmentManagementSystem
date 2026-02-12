// AppointmentManagementSystem.API/Controllers/AuditController.cs
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "SuperAdmin")]
    public class AuditController : ControllerBase
    {
        private readonly IAuditService _auditService;

        public AuditController(IAuditService auditService)
        {
            _auditService = auditService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAuditLogs([FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null, [FromQuery] Guid? userId = null, [FromQuery] string action = null)
        {
            var logs = await _auditService.GetAuditLogsAsync(fromDate, toDate, userId, action);
            return Ok(logs);
        }

        [HttpGet("entity/{entityType}/{entityId}")]
        public async Task<IActionResult> GetEntityAuditLogs(string entityType, Guid entityId)
        {
            var logs = await _auditService.GetEntityAuditLogsAsync(entityType, entityId);
            return Ok(logs);
        }

        [HttpDelete("clear-old")]
        public async Task<IActionResult> ClearOldLogs([FromQuery] int daysToKeep = 90)
        {
            await _auditService.ClearOldLogsAsync(daysToKeep);
            return Ok(new { Message = $"Old logs cleared (keeping last {daysToKeep} days)" });
        }
    }
}