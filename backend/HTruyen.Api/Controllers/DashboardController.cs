using System;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HTruyen.Application.Features;

namespace HTruyen.Api.Controllers
{
    [Authorize(Roles = "Admin,Moderator")]
    [ApiController]
    [Route("api/[controller]")]
    public class DashboardController : ControllerBase
    {
        private readonly IMediator _mediator;

        public DashboardController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
        {
            var result = await _mediator.Send(new GetAdminDashboardStatsQuery());
            return Ok(result);
        }

        [HttpGet("reports")]
        public async Task<IActionResult> GetPendingReports()
        {
            var result = await _mediator.Send(new GetPendingReportsQuery());
            return Ok(result);
        }

        [HttpPost("reports/{reportId}/resolve")]
        public async Task<IActionResult> ResolveReport(Guid reportId, [FromBody] ResolveReportRequest request)
        {
            if (string.IsNullOrEmpty(request.Action))
            {
                return BadRequest("Action is required (Approve/Dismiss).");
            }

            var success = await _mediator.Send(new ResolveReportCommand(reportId, request.Action));
            return Ok(new { success });
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetUsers([FromQuery] int page = 1, [FromQuery] string keyword = "")
        {
            var result = await _mediator.Send(new GetAdminUsersQuery(page, keyword));
            return Ok(result);
        }

        [HttpPost("users/{userId}/role")]
        public async Task<IActionResult> UpdateUserRole(Guid userId, [FromBody] UpdateRoleRequest request)
        {
            if (string.IsNullOrEmpty(request.NewRole))
            {
                return BadRequest("NewRole is required.");
            }

            var success = await _mediator.Send(new ResolveUserRoleCommand(userId, request.NewRole));
            return Ok(new { success });
        }

        [HttpPost("users/{userId}/toggle-ban")]
        public async Task<IActionResult> ToggleUserBan(Guid userId)
        {
            var success = await _mediator.Send(new ToggleUserBanCommand(userId));
            return Ok(new { success });
        }

        [HttpPost("sync-manga")]
        public async Task<IActionResult> TriggerSync()
        {
            var success = await _mediator.Send(new TriggerMangaSyncCommand());
            return Ok(new { success });
        }

        public class ResolveReportRequest
        {
            public string Action { get; set; } = string.Empty; // Approve or Dismiss
        }

        public class UpdateRoleRequest
        {
            public string NewRole { get; set; } = string.Empty;
        }
    }
}
