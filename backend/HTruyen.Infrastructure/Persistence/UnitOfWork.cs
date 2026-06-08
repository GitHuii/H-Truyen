using System;
using System.Threading.Tasks;
using HTruyen.Domain.Entities;
using HTruyen.Domain.Interfaces;

namespace HTruyen.Infrastructure.Persistence
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly HTruyenDbContext _context;

        public UnitOfWork(HTruyenDbContext context)
        {
            _context = context;
            Users = new Repository<User>(_context);
            Roles = new Repository<Role>(_context);
            UserRoles = new Repository<UserRole>(_context);
            RefreshTokens = new Repository<RefreshToken>(_context);
            Favorites = new Repository<Favorite>(_context);
            ReadingHistories = new Repository<ReadingHistory>(_context);
            ChaptersRead = new Repository<ChapterRead>(_context);
            Comments = new Repository<Comment>(_context);
            Replies = new Repository<Reply>(_context);
            CommentLikes = new Repository<CommentLike>(_context);
            Notifications = new Repository<Notification>(_context);
            Reports = new Repository<Report>(_context);
        }

        public IRepository<User> Users { get; private set; }
        public IRepository<Role> Roles { get; private set; }
        public IRepository<UserRole> UserRoles { get; private set; }
        public IRepository<RefreshToken> RefreshTokens { get; private set; }
        public IRepository<Favorite> Favorites { get; private set; }
        public IRepository<ReadingHistory> ReadingHistories { get; private set; }
        public IRepository<ChapterRead> ChaptersRead { get; private set; }
        public IRepository<Comment> Comments { get; private set; }
        public IRepository<Reply> Replies { get; private set; }
        public IRepository<CommentLike> CommentLikes { get; private set; }
        public IRepository<Notification> Notifications { get; private set; }
        public IRepository<Report> Reports { get; private set; }

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
