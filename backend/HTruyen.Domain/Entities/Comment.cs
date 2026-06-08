using System;
using System.Collections.Generic;

namespace HTruyen.Domain.Entities
{
    public class Comment
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; }
        public virtual User User { get; set; } = null!;
        public string MangaSlug { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsHidden { get; set; } = false; // Self-moderation field

        // Navigation properties
        public virtual ICollection<Reply> Replies { get; set; } = new List<Reply>();
        public virtual ICollection<CommentLike> CommentLikes { get; set; } = new List<CommentLike>();
        public virtual ICollection<Report> Reports { get; set; } = new List<Report>();
    }
}
