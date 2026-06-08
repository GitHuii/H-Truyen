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
    public class FavoriteController : ControllerBase
    {
        private readonly IMediator _mediator;

        public FavoriteController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<IActionResult> GetFavorites()
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var result = await _mediator.Send(new GetFavoritesQuery(userId));
            return Ok(result);
        }

        [HttpPost("toggle")]
        public async Task<IActionResult> ToggleFavorite([FromBody] FavoriteRequest request)
        {
            if (string.IsNullOrEmpty(request.MangaSlug)) return BadRequest("Manga slug is required.");
            
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var isAdded = await _mediator.Send(new ToggleFavoriteCommand(userId, request.MangaSlug));
            return Ok(new { isFavorited = isAdded });
        }

        public class FavoriteRequest
        {
            public string MangaSlug { get; set; } = string.Empty;
        }
    }
}
