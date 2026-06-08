using System;
using System.Security.Claims;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HTruyen.Application.Features;

namespace HTruyen.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CommentController : ControllerBase
    {
        private readonly IMediator _mediator;

        public CommentController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("{mangaSlug}")]
        public async Task<IActionResult> GetComments(string mangaSlug)
        {
            Guid? userId = null;
            if (User.Identity?.IsAuthenticated == true)
            {
                var claim = User.FindFirst(ClaimTypes.NameIdentifier);
                if (claim != null) userId = Guid.Parse(claim.Value);
            }

            var result = await _mediator.Send(new GetCommentsQuery(mangaSlug, userId));
            return Ok(result);
        }

        [Authorize]
        [HttpPost("add")]
        public async Task<IActionResult> AddComment([FromBody] AddCommentRequest request)
        {
            if (string.IsNullOrEmpty(request.MangaSlug) || string.IsNullOrEmpty(request.Content))
            {
                return BadRequest("MangaSlug and Content are required.");
            }

            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var result = await _mediator.Send(new AddCommentCommand(userId, request.MangaSlug, request.Content));
            return Ok(result);
        }

        [Authorize]
        [HttpPost("{commentId}/reply")]
        public async Task<IActionResult> AddReply(Guid commentId, [FromBody] AddReplyRequest request)
        {
            if (string.IsNullOrEmpty(request.Content))
            {
                return BadRequest("Content is required.");
            }

            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var result = await _mediator.Send(new AddReplyCommand(userId, commentId, request.Content));
            return Ok(result);
        }

        [Authorize]
        [HttpPost("{commentId}/like")]
        public async Task<IActionResult> LikeComment(Guid commentId)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var isLiked = await _mediator.Send(new LikeCommentCommand(userId, commentId));
            return Ok(new { liked = isLiked });
        }

        [Authorize]
        [HttpPost("{commentId}/report")]
        public async Task<IActionResult> ReportComment(Guid commentId, [FromBody] ReportRequest request)
        {
            if (string.IsNullOrEmpty(request.Reason))
            {
                return BadRequest("Reason is required.");
            }

            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            await _mediator.Send(new ReportCommentCommand(userId, commentId, request.Reason));
            return Ok(new { success = true });
        }

        #region Requests

        public class AddCommentRequest
        {
            public string MangaSlug { get; set; } = string.Empty;
            public string Content { get; set; } = string.Empty;
        }

        public class AddReplyRequest
        {
            public string Content { get; set; } = string.Empty;
        }

        public class ReportRequest
        {
            public string Reason { get; set; } = string.Empty;
        }

        #endregion
    }
}
