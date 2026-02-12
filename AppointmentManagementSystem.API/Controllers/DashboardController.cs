// AppointmentManagementSystem.API/Controllers/DashboardController.cs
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
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet("ministry")]
        [Authorize(Roles = "Ministry,SuperAdmin")]
        public async Task<IActionResult> GetMinistryDashboard([FromQuery] string city = null, [FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
        {
            var response = await _dashboardService.GetMinistryDashboardAsync(city, fromDate, toDate);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("super-admin")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> GetSuperAdminDashboard([FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
        {
            var response = await _dashboardService.GetSuperAdminDashboardAsync(fromDate, toDate);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("center/{centerId}")]
        [Authorize(Roles = "TrainingCenter,SuperAdmin")]
        public async Task<IActionResult> GetCenterDashboard(Guid centerId, [FromQuery] DateTime date)
        {
            var response = await _dashboardService.GetCenterDashboardAsync(centerId, date);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("oep/{oepId}")]
        [Authorize(Roles = "OEP,SuperAdmin")]
        public async Task<IActionResult> GetOEPDashboard(Guid oepId, [FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
        {
            var response = await _dashboardService.GetOEPDashboardAsync(oepId, fromDate, toDate);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("statistics")]
        public async Task<IActionResult> GetStatistics([FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
        {
            var userId = GetUserIdFromToken();
            if (userId == Guid.Empty)
                return Unauthorized();

            var roleId = GetUserRoleId();
            if (roleId == 0)
                return Unauthorized();

            var response = await _dashboardService.GetStatisticsAsync(roleId, userId, fromDate, toDate);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("recent-activities")]
        public async Task<IActionResult> GetRecentActivities([FromQuery] int count = 10)
        {
            var userId = GetUserIdFromToken();
            if (userId == Guid.Empty)
                return Unauthorized();

            var roleId = GetUserRoleId();
            if (roleId == 0)
                return Unauthorized();

            var response = await _dashboardService.GetRecentActivitiesAsync(roleId, userId, count);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("charts")]
        [Authorize(Roles = "SuperAdmin,Ministry")]
        public async Task<IActionResult> GetChartsData([FromQuery] string chartType, [FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
        {
            var response = await _dashboardService.GetChartsDataAsync(chartType, fromDate, toDate);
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

        private int GetUserRoleId()
        {
            var roleClaim = User.FindFirst("role")?.Value;
            if (string.IsNullOrEmpty(roleClaim))
                return 0;

            return roleClaim switch
            {
                "Citizen" => 1,
                "TrainingCenter" => 2,
                "Ministry" => 3,
                "SuperAdmin" => 4,
                "OEP" => 5,
                _ => 0
            };
        }
    }
}