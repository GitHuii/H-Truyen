using System;
using System.Collections.Generic;

namespace HTruyen.Application.DTOs
{
    public class UserDto
    {
        public Guid Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public bool IsBanned { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? DisplayName { get; set; }
        public string? Bio { get; set; }
        public string ReaderOrientation { get; set; } = "vertical";
        public bool ZenModeDefault { get; set; }
        public bool AutoNext { get; set; }
        public bool NotificationEnabled { get; set; }
        public int ExperiencePoints { get; set; }
        public int Level { get; set; }
        public string? Badges { get; set; }
    }

    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int TotalItems { get; set; }
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
    }

    public class AuthResponse
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public UserDto User { get; set; } = null!;
    }

    public class ReplyDto
    {
        public Guid Id { get; set; }
        public Guid CommentId { get; set; }
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class CommentDto
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int LikesCount { get; set; }
        public bool IsLiked { get; set; }
        public bool IsHidden { get; set; }
        public List<ReplyDto> Replies { get; set; } = new();
    }

    public class FavoriteDto
    {
        public Guid Id { get; set; }
        public string MangaSlug { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        // We can bind extra metadata from API when displaying favorites
        public string Name { get; set; } = string.Empty;
        public string ThumbUrl { get; set; } = string.Empty;
        public string LatestChapter { get; set; } = string.Empty;
    }

    public class ReadingHistoryDto
    {
        public Guid Id { get; set; }
        public string MangaSlug { get; set; } = string.Empty;
        public string ChapterSlug { get; set; } = string.Empty;
        public double ScrollPosition { get; set; }
        public DateTime ReadAt { get; set; }
        // Extra properties populated from API
        public string MangaName { get; set; } = string.Empty;
        public string ThumbUrl { get; set; } = string.Empty;
    }

    public class NotificationDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class ReportDto
    {
        public Guid Id { get; set; }
        public Guid CommentId { get; set; }
        public string CommentContent { get; set; } = string.Empty;
        public string ReportedBy { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class DashboardStatsDto
    {
        public int TotalUsers { get; set; }
        public int TotalReads { get; set; }
        public int TotalComments { get; set; }
        public List<MangaStatItem> TopFollowed { get; set; } = new();
        public List<MangaStatItem> TopRead { get; set; } = new();
    }

    public class MangaStatItem
    {
        public string Slug { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class UserCommentDto
    {
        public Guid Id { get; set; }
        public string Content { get; set; } = string.Empty;
        public string MangaSlug { get; set; } = string.Empty;
        public string MangaName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
