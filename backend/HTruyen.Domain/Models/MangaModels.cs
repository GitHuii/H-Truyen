using System;
using System.Collections.Generic;

namespace HTruyen.Domain.Models
{
    public class MangaItem
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string ThumbUrl { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }
        public string? LatestChapterName { get; set; }
        public string? LatestChapterApiUrl { get; set; }
        public List<string> Categories { get; set; } = new();
    }

    public class MangaListResponse
    {
        public List<MangaItem> Items { get; set; } = new();
        public string CdnImageDomain { get; set; } = string.Empty;
        public int TotalItems { get; set; }
        public int TotalItemsPerPage { get; set; }
        public int CurrentPage { get; set; }
    }

    public class MangaChapterInfo
    {
        public string ChapterName { get; set; } = string.Empty;
        public string ChapterTitle { get; set; } = string.Empty;
        public string Filename { get; set; } = string.Empty;
        public string ChapterApiUrl { get; set; } = string.Empty;
    }

    public class MangaDetail
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string OriginName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string ThumbUrl { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }
        public List<string> Categories { get; set; } = new();
        public List<MangaChapterInfo> Chapters { get; set; } = new();
        public string CdnImageDomain { get; set; } = string.Empty;
    }

    public class ChapterPageImage
    {
        public int PageNumber { get; set; }
        public string FileName { get; set; } = string.Empty;
    }

    public class ChapterDetail
    {
        public string Id { get; set; } = string.Empty;
        public string ComicName { get; set; } = string.Empty;
        public string ChapterName { get; set; } = string.Empty;
        public string ChapterTitle { get; set; } = string.Empty;
        public string DomainCdn { get; set; } = string.Empty;
        public string ChapterPath { get; set; } = string.Empty;
        public List<ChapterPageImage> Images { get; set; } = new();
    }

    public class CategoryItem
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
    }
}
