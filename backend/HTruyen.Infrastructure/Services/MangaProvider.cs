using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using HTruyen.Domain.Interfaces;
using HTruyen.Domain.Models;

namespace HTruyen.Infrastructure.Services
{
    public class MangaProvider : IMangaProvider
    {
        private readonly HttpClient _httpClient;
        private const string BaseUrl = "https://otruyenapi.com/v1/api";

        public MangaProvider(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<MangaListResponse> GetLatestComicsAsync(int page)
        {
            var url = $"{BaseUrl}/danh-sach/truyen-moi?page={page}";
            return await FetchMangaListAsync(url);
        }

        public async Task<MangaListResponse> GetCompletedComicsAsync(int page)
        {
            var url = $"{BaseUrl}/danh-sach/hoan-thanh?page={page}";
            return await FetchMangaListAsync(url);
        }

        public async Task<MangaDetail> GetComicDetailAsync(string slug)
        {
            var url = $"{BaseUrl}/truyen-tranh/{slug}";
            var response = await _httpClient.GetFromJsonAsync<ApiMangaDetailResponse>(url);

            if (response == null || response.Status != "success" || response.Data?.Item == null)
            {
                throw new Exception($"Failed to fetch manga detail for slug: {slug}");
            }

            var data = response.Data;
            var item = data.Item;

            var detail = new MangaDetail
            {
                Id = item.Id ?? string.Empty,
                Name = item.Name ?? string.Empty,
                Slug = item.Slug ?? string.Empty,
                OriginName = item.OriginName != null && item.OriginName.Any() ? string.Join(", ", item.OriginName) : string.Empty,
                Description = item.Content ?? string.Empty,
                Status = item.Status ?? string.Empty,
                ThumbUrl = item.ThumbUrl ?? string.Empty,
                Author = item.Author != null && item.Author.Any() ? string.Join(", ", item.Author) : "Đang cập nhật",
                UpdatedAt = item.UpdatedAt,
                CdnImageDomain = data.AppDomainCdnImage ?? "https://img.otruyenapi.com",
                Categories = item.Category?.Select(c => c.Name ?? string.Empty).ToList() ?? new List<string>()
            };

            // Parse chapters from servers list
            if (item.Chapters != null)
            {
                foreach (var server in item.Chapters)
                {
                    if (server.ServerData != null)
                    {
                        foreach (var chap in server.ServerData)
                        {
                            detail.Chapters.Add(new MangaChapterInfo
                            {
                                ChapterName = chap.ChapterName ?? string.Empty,
                                ChapterTitle = chap.ChapterTitle ?? string.Empty,
                                Filename = chap.Filename ?? string.Empty,
                                ChapterApiUrl = chap.ChapterApiData ?? string.Empty
                            });
                        }
                    }
                    // Break after first server or accumulate? Usually first server is fine.
                    break;
                }
            }

            return detail;
        }

        public async Task<MangaListResponse> SearchComicsAsync(string keyword, int page)
        {
            var encodedKeyword = Uri.EscapeDataString(keyword);
            var url = $"{BaseUrl}/tim-kiem?keyword={encodedKeyword}&page={page}";
            return await FetchMangaListAsync(url);
        }

        public async Task<ChapterDetail> GetChapterDetailAsync(string chapterApiUrl)
        {
            if (string.IsNullOrWhiteSpace(chapterApiUrl))
            {
                throw new ArgumentException("Chapter API URL cannot be null or empty.", nameof(chapterApiUrl));
            }

            // If it is a relative URI, try to resolve it to an absolute URL
            if (!Uri.TryCreate(chapterApiUrl, UriKind.Absolute, out _))
            {
                if (chapterApiUrl.StartsWith("/v1/api"))
                {
                    chapterApiUrl = "https://otruyenapi.com" + chapterApiUrl;
                }
                else if (chapterApiUrl.StartsWith("v1/api"))
                {
                    chapterApiUrl = "https://otruyenapi.com/" + chapterApiUrl;
                }
                else
                {
                    throw new ArgumentException($"The request URI '{chapterApiUrl}' is not a valid absolute URI.", nameof(chapterApiUrl));
                }
            }

            // The chapterApiUrl is a full URL e.g. https://sv1.otruyencdn.com/v1/api/chapter/6a265243e0d753f32e5b6b9b
            var response = await _httpClient.GetFromJsonAsync<ApiChapterResponse>(chapterApiUrl);

            if (response == null || response.Status != "success" || response.Data?.Item == null)
            {
                throw new Exception($"Failed to fetch chapter detail from: {chapterApiUrl}");
            }

            var data = response.Data;
            var item = data.Item;

            var detail = new ChapterDetail
            {
                Id = item.Id ?? string.Empty,
                ComicName = item.ComicName ?? string.Empty,
                ChapterName = item.ChapterName ?? string.Empty,
                ChapterTitle = item.ChapterTitle ?? string.Empty,
                DomainCdn = data.DomainCdn ?? "https://sv1.otruyencdn.com",
                ChapterPath = item.ChapterPath ?? string.Empty,
                Images = item.ChapterImage?.Select(img => new ChapterPageImage
                {
                    PageNumber = img.ImagePage,
                    FileName = img.ImageFile ?? string.Empty
                }).ToList() ?? new List<ChapterPageImage>()
            };

            return detail;
        }

        public async Task<List<CategoryItem>> GetCategoriesAsync()
        {
            var url = $"{BaseUrl}/the-loai";
            var response = await _httpClient.GetFromJsonAsync<ApiCategoriesResponse>(url);

            if (response == null || response.Status != "success" || response.Data?.Items == null)
            {
                return new List<CategoryItem>();
            }

            return response.Data.Items.Select(c => new CategoryItem
            {
                Id = c.Id ?? string.Empty,
                Name = c.Name ?? string.Empty,
                Slug = c.Slug ?? string.Empty
            }).ToList();
        }

        public async Task<MangaListResponse> GetComicsByCategoryAsync(string categorySlug, int page)
        {
            var url = $"{BaseUrl}/the-loai/{categorySlug}?page={page}";
            return await FetchMangaListAsync(url);
        }

        public async Task<MangaListResponse> GetComicsByListTypeAsync(string listType, int page)
        {
            var url = $"{BaseUrl}/danh-sach/{listType}?page={page}";
            return await FetchMangaListAsync(url);
        }

        private async Task<MangaListResponse> FetchMangaListAsync(string url)
        {
            var response = await _httpClient.GetFromJsonAsync<ApiMangaListResponse>(url);

            if (response == null || response.Status != "success" || response.Data == null)
            {
                return new MangaListResponse();
            }

            var data = response.Data;
            var cdnDomain = data.AppDomainCdnImage ?? "https://img.otruyenapi.com";

            var result = new MangaListResponse
            {
                CdnImageDomain = cdnDomain,
                TotalItems = data.Params?.Pagination?.TotalItems ?? 0,
                TotalItemsPerPage = data.Params?.Pagination?.TotalItemsPerPage ?? 24,
                CurrentPage = data.Params?.Pagination?.CurrentPage ?? 1,
                Items = data.Items?
                    .Where(item => item.ChaptersLatest != null && item.ChaptersLatest.Any())
                    .Select(item => new MangaItem
                    {
                        Id = item.Id ?? string.Empty,
                        Name = item.Name ?? string.Empty,
                        Slug = item.Slug ?? string.Empty,
                        Status = item.Status ?? string.Empty,
                        ThumbUrl = item.ThumbUrl ?? string.Empty,
                        Author = item.Author != null && item.Author.Any() ? string.Join(", ", item.Author) : "Đang cập nhật",
                        UpdatedAt = item.UpdatedAt,
                        LatestChapterName = item.ChaptersLatest?.FirstOrDefault()?.ChapterName,
                        LatestChapterApiUrl = item.ChaptersLatest?.FirstOrDefault()?.ChapterApiData,
                        Categories = item.Category?.Select(c => c.Name ?? string.Empty).ToList() ?? new List<string>()
                    }).ToList() ?? new List<MangaItem>()
            };

            return result;
        }

        #region API DTOs for Deserialization

        private class ApiMangaListResponse
        {
            [JsonPropertyName("status")] public string Status { get; set; } = string.Empty;
            [JsonPropertyName("data")] public ListResponseData? Data { get; set; }
        }

        private class ListResponseData
        {
            [JsonPropertyName("items")] public List<ApiMangaItem>? Items { get; set; }
            [JsonPropertyName("APP_DOMAIN_CDN_IMAGE")] public string? AppDomainCdnImage { get; set; }
            [JsonPropertyName("params")] public ParamsInfo? Params { get; set; }
        }

        private class ApiMangaItem
        {
            [JsonPropertyName("_id")] public string? Id { get; set; }
            [JsonPropertyName("name")] public string? Name { get; set; }
            [JsonPropertyName("slug")] public string? Slug { get; set; }
            [JsonPropertyName("status")] public string? Status { get; set; }
            [JsonPropertyName("thumb_url")] public string? ThumbUrl { get; set; }
            [JsonPropertyName("author")] public List<string>? Author { get; set; }
            [JsonPropertyName("updatedAt")] public DateTime UpdatedAt { get; set; }
            [JsonPropertyName("category")] public List<ApiCategory>? Category { get; set; }
            [JsonPropertyName("chaptersLatest")] public List<ApiChapterLatest>? ChaptersLatest { get; set; }
        }

        private class ApiCategory
        {
            [JsonPropertyName("id")] public string? Id { get; set; }
            [JsonPropertyName("name")] public string? Name { get; set; }
            [JsonPropertyName("slug")] public string? Slug { get; set; }
        }

        private class ApiChapterLatest
        {
            [JsonPropertyName("filename")] public string? Filename { get; set; }
            [JsonPropertyName("chapter_name")] public string? ChapterName { get; set; }
            [JsonPropertyName("chapter_title")] public string? ChapterTitle { get; set; }
            [JsonPropertyName("chapter_api_data")] public string? ChapterApiData { get; set; }
        }

        private class ParamsInfo
        {
            [JsonPropertyName("pagination")] public PaginationInfo? Pagination { get; set; }
        }

        private class PaginationInfo
        {
            [JsonPropertyName("totalItems")] public int TotalItems { get; set; }
            [JsonPropertyName("totalItemsPerPage")] public int TotalItemsPerPage { get; set; }
            [JsonPropertyName("currentPage")] public int CurrentPage { get; set; }
        }

        private class ApiMangaDetailResponse
        {
            [JsonPropertyName("status")] public string Status { get; set; } = string.Empty;
            [JsonPropertyName("data")] public DetailResponseData? Data { get; set; }
        }

        private class DetailResponseData
        {
            [JsonPropertyName("item")] public ApiMangaDetailItem? Item { get; set; }
            [JsonPropertyName("APP_DOMAIN_CDN_IMAGE")] public string? AppDomainCdnImage { get; set; }
        }

        private class ApiMangaDetailItem
        {
            [JsonPropertyName("_id")] public string? Id { get; set; }
            [JsonPropertyName("name")] public string? Name { get; set; }
            [JsonPropertyName("slug")] public string? Slug { get; set; }
            [JsonPropertyName("origin_name")] public List<string>? OriginName { get; set; }
            [JsonPropertyName("content")] public string? Content { get; set; }
            [JsonPropertyName("status")] public string? Status { get; set; }
            [JsonPropertyName("thumb_url")] public string? ThumbUrl { get; set; }
            [JsonPropertyName("author")] public List<string>? Author { get; set; }
            [JsonPropertyName("updatedAt")] public DateTime UpdatedAt { get; set; }
            [JsonPropertyName("category")] public List<ApiCategory>? Category { get; set; }
            [JsonPropertyName("chapters")] public List<ApiServerInfo>? Chapters { get; set; }
        }

        private class ApiServerInfo
        {
            [JsonPropertyName("server_name")] public string? ServerName { get; set; }
            [JsonPropertyName("server_data")] public List<ApiChapterLatest>? ServerData { get; set; }
        }

        private class ApiChapterResponse
        {
            [JsonPropertyName("status")] public string Status { get; set; } = string.Empty;
            [JsonPropertyName("data")] public ChapterResponseData? Data { get; set; }
        }

        private class ChapterResponseData
        {
            [JsonPropertyName("domain_cdn")] public string? DomainCdn { get; set; }
            [JsonPropertyName("item")] public ApiChapterItem? Item { get; set; }
        }

        private class ApiChapterItem
        {
            [JsonPropertyName("_id")] public string? Id { get; set; }
            [JsonPropertyName("comic_name")] public string? ComicName { get; set; }
            [JsonPropertyName("chapter_name")] public string? ChapterName { get; set; }
            [JsonPropertyName("chapter_title")] public string? ChapterTitle { get; set; }
            [JsonPropertyName("chapter_path")] public string? ChapterPath { get; set; }
            [JsonPropertyName("chapter_image")] public List<ApiChapterImage>? ChapterImage { get; set; }
        }

        private class ApiChapterImage
        {
            [JsonPropertyName("image_page")] public int ImagePage { get; set; }
            [JsonPropertyName("image_file")] public string? ImageFile { get; set; }
        }

        private class ApiCategoriesResponse
        {
            [JsonPropertyName("status")] public string Status { get; set; } = string.Empty;
            [JsonPropertyName("data")] public CategoriesResponseData? Data { get; set; }
        }

        private class CategoriesResponseData
        {
            [JsonPropertyName("items")] public List<ApiCategory>? Items { get; set; }
        }

        #endregion
    }
}
