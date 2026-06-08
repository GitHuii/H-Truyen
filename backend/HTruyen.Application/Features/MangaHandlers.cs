using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using HTruyen.Domain.Interfaces;
using HTruyen.Domain.Models;

namespace HTruyen.Application.Features
{
    #region Requests

    public record GetLatestComicsQuery(int Page) : IRequest<MangaListResponse>;

    public record GetCompletedComicsQuery(int Page) : IRequest<MangaListResponse>;

    public record GetComicDetailsQuery(string Slug) : IRequest<MangaDetail>;

    public record SearchComicsQuery(string Keyword, int Page) : IRequest<MangaListResponse>;

    public record GetChapterDetailQuery(string ChapterApiUrl) : IRequest<ChapterDetail>;

    public record GetCategoriesQuery : IRequest<List<CategoryItem>>;

    public record GetComicsByCategoryQuery(string CategorySlug, int Page) : IRequest<MangaListResponse>;

    public record GetComicsByListTypeQuery(string ListType, int Page) : IRequest<MangaListResponse>;

    #endregion

    #region Handlers

    public class MangaHandlers :
        IRequestHandler<GetLatestComicsQuery, MangaListResponse>,
        IRequestHandler<GetCompletedComicsQuery, MangaListResponse>,
        IRequestHandler<GetComicDetailsQuery, MangaDetail>,
        IRequestHandler<SearchComicsQuery, MangaListResponse>,
        IRequestHandler<GetChapterDetailQuery, ChapterDetail>,
        IRequestHandler<GetCategoriesQuery, List<CategoryItem>>,
        IRequestHandler<GetComicsByCategoryQuery, MangaListResponse>,
        IRequestHandler<GetComicsByListTypeQuery, MangaListResponse>
    {
        private readonly IMangaProvider _mangaProvider;
        private readonly ICacheService _cacheService;

        public MangaHandlers(IMangaProvider mangaProvider, ICacheService cacheService)
        {
            _mangaProvider = mangaProvider;
            _cacheService = cacheService;
        }

        public async Task<MangaListResponse> Handle(GetLatestComicsQuery request, CancellationToken cancellationToken)
        {
            var cacheKey = $"latest_manga:{request.Page}";
            var cached = await _cacheService.GetAsync<MangaListResponse>(cacheKey);
            if (cached != null) return cached;

            var result = await _mangaProvider.GetLatestComicsAsync(request.Page);
            await _cacheService.SetAsync(cacheKey, result, TimeSpan.FromMinutes(10));
            return result;
        }

        public async Task<MangaListResponse> Handle(GetCompletedComicsQuery request, CancellationToken cancellationToken)
        {
            var cacheKey = $"completed_manga:{request.Page}";
            var cached = await _cacheService.GetAsync<MangaListResponse>(cacheKey);
            if (cached != null) return cached;

            var result = await _mangaProvider.GetCompletedComicsAsync(request.Page);
            await _cacheService.SetAsync(cacheKey, result, TimeSpan.FromMinutes(30));
            return result;
        }

        public async Task<MangaDetail> Handle(GetComicDetailsQuery request, CancellationToken cancellationToken)
        {
            var cacheKey = $"manga:{request.Slug}";
            var cached = await _cacheService.GetAsync<MangaDetail>(cacheKey);
            if (cached != null) return cached;

            var result = await _mangaProvider.GetComicDetailAsync(request.Slug);
            await _cacheService.SetAsync(cacheKey, result, TimeSpan.FromHours(2));
            return result;
        }

        public async Task<MangaListResponse> Handle(SearchComicsQuery request, CancellationToken cancellationToken)
        {
            // Do not cache search queries as they are highly dynamic
            return await _mangaProvider.SearchComicsAsync(request.Keyword, request.Page);
        }

        public async Task<ChapterDetail> Handle(GetChapterDetailQuery request, CancellationToken cancellationToken)
        {
            // Hash the API URL to create a safe cache key
            var hashKey = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(request.ChapterApiUrl))
                .Replace("/", "_").Replace("+", "-").Replace("=", "");
            var cacheKey = $"chapter:{hashKey}";

            var cached = await _cacheService.GetAsync<ChapterDetail>(cacheKey);
            if (cached != null) return cached;

            var result = await _mangaProvider.GetChapterDetailAsync(request.ChapterApiUrl);
            await _cacheService.SetAsync(cacheKey, result, TimeSpan.FromDays(1)); // Cache chapters for 24 hours
            return result;
        }

        public async Task<List<CategoryItem>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken)
        {
            var cacheKey = "manga:categories";
            var cached = await _cacheService.GetAsync<List<CategoryItem>>(cacheKey);
            if (cached != null) return cached;

            var result = await _mangaProvider.GetCategoriesAsync();
            await _cacheService.SetAsync(cacheKey, result, TimeSpan.FromDays(1));
            return result;
        }

        public async Task<MangaListResponse> Handle(GetComicsByCategoryQuery request, CancellationToken cancellationToken)
        {
            var cacheKey = $"category:{request.CategorySlug}:{request.Page}";
            var cached = await _cacheService.GetAsync<MangaListResponse>(cacheKey);
            if (cached != null) return cached;

            var result = await _mangaProvider.GetComicsByCategoryAsync(request.CategorySlug, request.Page);
            await _cacheService.SetAsync(cacheKey, result, TimeSpan.FromHours(1));
            return result;
        }

        public async Task<MangaListResponse> Handle(GetComicsByListTypeQuery request, CancellationToken cancellationToken)
        {
            var cacheKey = $"list_manga:{request.ListType}:{request.Page}";
            var cached = await _cacheService.GetAsync<MangaListResponse>(cacheKey);
            if (cached != null) return cached;

            var result = await _mangaProvider.GetComicsByListTypeAsync(request.ListType, request.Page);
            await _cacheService.SetAsync(cacheKey, result, TimeSpan.FromMinutes(10));
            return result;
        }
    }

    #endregion
}
