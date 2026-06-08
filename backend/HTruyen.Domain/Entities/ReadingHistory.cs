using System;

namespace HTruyen.Domain.Entities
{
    public class ReadingHistory
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; }
        public virtual User User { get; set; } = null!;
        public string MangaSlug { get; set; } = string.Empty;
        public string ChapterSlug { get; set; } = string.Empty;
        public double ScrollPosition { get; set; } = 0; // Scroll percent or pixel position
        public DateTime ReadAt { get; set; } = DateTime.UtcNow;
    }
}
