using System;
using System.Threading.Tasks;
using HTruyen.Domain.Entities;

namespace HTruyen.Domain.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IRepository<User> Users { get; }
        IRepository<Role> Roles { get; }
        IRepository<UserRole> UserRoles { get; }
        IRepository<RefreshToken> RefreshTokens { get; }
        IRepository<Favorite> Favorites { get; }
        IRepository<ReadingHistory> ReadingHistories { get; }
        IRepository<ChapterRead> ChaptersRead { get; }
        IRepository<Comment> Comments { get; }
        IRepository<Reply> Replies { get; }
        IRepository<CommentLike> CommentLikes { get; }
        IRepository<Notification> Notifications { get; }
        IRepository<Report> Reports { get; }

        Task<int> SaveChangesAsync();
    }
}
