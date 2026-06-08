using System;

namespace HTruyen.Domain.Entities
{
    public class CommentLike
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid CommentId { get; set; }
        public virtual Comment Comment { get; set; } = null!;
        public Guid UserId { get; set; }
        public virtual User User { get; set; } = null!;
    }
}
