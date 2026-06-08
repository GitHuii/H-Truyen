using System;
using System.Net.Http;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using HTruyen.Application.Features;

namespace HTruyen.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MangaController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly HttpClient _httpClient;

        public MangaController(IMediator mediator, IHttpClientFactory httpClientFactory)
        {
            _mediator = mediator;
            _httpClient = httpClientFactory.CreateClient("ImageProxy");
        }

        [HttpGet("latest")]
        public async Task<IActionResult> GetLatest([FromQuery] int page = 1)
        {
            var result = await _mediator.Send(new GetLatestComicsQuery(page));
            return Ok(result);
        }

        [HttpGet("completed")]
        public async Task<IActionResult> GetCompleted([FromQuery] int page = 1)
        {
            var result = await _mediator.Send(new GetCompletedComicsQuery(page));
            return Ok(result);
        }

        [HttpGet("list/{listType}")]
        public async Task<IActionResult> GetByListType(string listType, [FromQuery] int page = 1)
        {
            var result = await _mediator.Send(new GetComicsByListTypeQuery(listType, page));
            return Ok(result);
        }

        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] string keyword, [FromQuery] int page = 1)
        {
            if (string.IsNullOrEmpty(keyword)) return BadRequest("Keyword cannot be empty.");
            var result = await _mediator.Send(new SearchComicsQuery(keyword, page));
            return Ok(result);
        }

        [HttpGet("categories")]
        public async Task<IActionResult> GetCategories()
        {
            var result = await _mediator.Send(new GetCategoriesQuery());
            return Ok(result);
        }

        [HttpGet("category/{slug}")]
        public async Task<IActionResult> GetByCategory(string slug, [FromQuery] int page = 1)
        {
            var result = await _mediator.Send(new GetComicsByCategoryQuery(slug, page));
            return Ok(result);
        }

        [HttpGet("detail/{slug}")]
        public async Task<IActionResult> GetDetail(string slug)
        {
            var result = await _mediator.Send(new GetComicDetailsQuery(slug));
            return Ok(result);
        }

        [HttpGet("chapter")]
        public async Task<IActionResult> GetChapter([FromQuery] string url)
        {
            if (string.IsNullOrEmpty(url) || url.Trim().Equals("undefined", StringComparison.OrdinalIgnoreCase)) 
                return BadRequest("Url is required and must be a valid absolute or relative path.");
            var result = await _mediator.Send(new GetChapterDetailQuery(url));
            return Ok(result);
        }

        [HttpGet("image-proxy")]
        public async Task<IActionResult> ImageProxy([FromQuery] string url)
        {
            if (string.IsNullOrEmpty(url)) return BadRequest("Image url is required.");

            try
            {
                // Set referer or user agent to bypass CDN hotlinking block if any
                var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                
                // Set referer to domain of the image if possible, or otruyen.cc
                var uri = new Uri(url);
                request.Headers.Referrer = new Uri($"{uri.Scheme}://{uri.Host}");

                var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode((int)response.StatusCode, "Failed to load image from upstream CDN.");
                }

                var content = response.Content;
                var contentType = content.Headers.ContentType?.ToString() ?? "image/jpeg";
                var stream = await content.ReadAsStreamAsync();

                // Set caching headers for browser caching (7 days)
                Response.Headers.CacheControl = "public,max-age=604800";

                return File(stream, contentType);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal proxy error: {ex.Message}");
            }
        }
    }
}
