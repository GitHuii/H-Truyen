using System;
using System.Security.Claims;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HTruyen.Application.Features;

namespace HTruyen.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly IMediator _mediator;

        public UserController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var result = await _mediator.Send(new GetProfileQuery(userId));
            return Ok(result);
        }

        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var result = await _mediator.Send(new UpdateProfileCommand(userId, request.DisplayName, request.AvatarUrl, request.Bio));
            return Ok(result);
        }

        [HttpPut("preferences")]
        public async Task<IActionResult> UpdatePreferences([FromBody] UpdatePreferencesRequest request)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var result = await _mediator.Send(new UpdatePreferencesCommand(
                userId, 
                request.ReaderOrientation ?? "vertical", 
                request.ZenModeDefault, 
                request.AutoNext, 
                request.NotificationEnabled));
            return Ok(result);
        }

        [HttpPut("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            if (string.IsNullOrEmpty(request.CurrentPassword) || string.IsNullOrEmpty(request.NewPassword))
            {
                return BadRequest("Mật khẩu hiện tại và mật khẩu mới là bắt buộc.");
            }

            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var success = await _mediator.Send(new ChangePasswordCommand(userId, request.CurrentPassword, request.NewPassword));
            return Ok(new { success });
        }

        [HttpPost("revoke-sessions")]
        public async Task<IActionResult> RevokeSessions([FromBody] RevokeSessionsRequest request)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var success = await _mediator.Send(new RevokeSessionsCommand(userId, request.CurrentRefreshToken));
            return Ok(new { success });
        }

        [HttpDelete("history")]
        public async Task<IActionResult> DeleteHistory([FromQuery] string? mangaSlug = null)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var success = await _mediator.Send(new DeleteHistoryCommand(userId, mangaSlug));
            return Ok(new { success });
        }

        [HttpGet("comments")]
        public async Task<IActionResult> GetCommentHistory()
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var result = await _mediator.Send(new GetCommentHistoryQuery(userId));
            return Ok(result);
        }

        #region Requests DTOs

        public class UpdateProfileRequest
        {
            public string? DisplayName { get; set; }
            public string? AvatarUrl { get; set; }
            public string? Bio { get; set; }
        }

        public class UpdatePreferencesRequest
        {
            public string? ReaderOrientation { get; set; }
            public bool ZenModeDefault { get; set; }
            public bool AutoNext { get; set; }
            public bool NotificationEnabled { get; set; }
        }

        public class ChangePasswordRequest
        {
            public string CurrentPassword { get; set; } = string.Empty;
            public string NewPassword { get; set; } = string.Empty;
        }

        public class RevokeSessionsRequest
        {
            public string CurrentRefreshToken { get; set; } = string.Empty;
        }

        #endregion
    }
}
