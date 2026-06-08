using System;
using System.Collections.Generic;

namespace HTruyen.Domain.Entities
{
    public class User
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLoginAt { get; set; }
        public bool IsBanned { get; set; } = false;
        public string? DisplayName { get; set; }
        public string? Bio { get; set; }
        public string ReaderOrientation { get; set; } = "vertical";
        public bool ZenModeDefault { get; set; } = false;
        public bool AutoNext { get; set; } = false;
        public bool NotificationEnabled { get; set; } = true;
        public int ExperiencePoints { get; set; } = 0;
        public int Level { get; set; } = 1;
        public string? Badges { get; set; }

        // Navigation properties
        public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
        public virtual ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
        public virtual ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
        public virtual ICollection<ReadingHistory> ReadingHistories { get; set; } = new List<ReadingHistory>();
        public virtual ICollection<ChapterRead> ChaptersRead { get; set; } = new List<ChapterRead>();
        public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
        public virtual ICollection<Reply> Replies { get; set; } = new List<Reply>();
        public virtual ICollection<CommentLike> CommentLikes { get; set; } = new List<CommentLike>();
        public virtual ICollection<Report> Reports { get; set; } = new List<Report>();
        public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    }
}
