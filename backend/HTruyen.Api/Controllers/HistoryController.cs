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
    public class HistoryController : ControllerBase
    {
        private readonly IMediator _mediator;

        public HistoryController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<IActionResult> GetHistory()
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var result = await _mediator.Send(new GetReadingHistoryQuery(userId));
            return Ok(result);
        }

        [HttpPost("save")]
        public async Task<IActionResult> SaveHistory([FromBody] SaveHistoryRequest request)
        {
            if (string.IsNullOrEmpty(request.MangaSlug) || string.IsNullOrEmpty(request.ChapterSlug))
            {
                return BadRequest("MangaSlug and ChapterSlug are required.");
            }

            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            await _mediator.Send(new SaveReadingHistoryCommand(userId, request.MangaSlug, request.ChapterSlug, request.ScrollPosition));
            return Ok(new { success = true });
        }

        [HttpGet("chapters-read/{mangaSlug}")]
        public async Task<IActionResult> GetChaptersRead(string mangaSlug)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var result = await _mediator.Send(new GetChaptersReadQuery(userId, mangaSlug));
            return Ok(result);
        }

        [HttpPost("mark-read")]
        public async Task<IActionResult> MarkChapterRead([FromBody] MarkReadRequest request)
        {
            if (string.IsNullOrEmpty(request.MangaSlug) || string.IsNullOrEmpty(request.ChapterSlug))
            {
                return BadRequest("MangaSlug and ChapterSlug are required.");
            }

            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            await _mediator.Send(new MarkChapterReadCommand(userId, request.MangaSlug, request.ChapterSlug));
            return Ok(new { success = true });
        }

        #region Requests

        public class SaveHistoryRequest
        {
            public string MangaSlug { get; set; } = string.Empty;
            public string ChapterSlug { get; set; } = string.Empty;
            public double ScrollPosition { get; set; }
        }

        public class MarkReadRequest
        {
            public string MangaSlug { get; set; } = string.Empty;
            public string ChapterSlug { get; set; } = string.Empty;
        }

        #endregion
    }
}
