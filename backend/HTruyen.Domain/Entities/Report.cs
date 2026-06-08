using System;

namespace HTruyen.Domain.Entities
{
    public class Report
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid CommentId { get; set; }
        public virtual Comment Comment { get; set; } = null!;
        public Guid UserId { get; set; }
        public virtual User User { get; set; } = null!;
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending"; // Pending, Resolved, Dismissed
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
