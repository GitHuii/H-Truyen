using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using HTruyen.Domain.Entities;
using HTruyen.Domain.Interfaces;
using HTruyen.Application.DTOs;

namespace HTruyen.Application.Features
{
    #region Requests

    // Favorites
    public record ToggleFavoriteCommand(Guid UserId, string MangaSlug) : IRequest<bool>;
    public record GetFavoritesQuery(Guid UserId) : IRequest<List<FavoriteDto>>;

    // History
    public record SaveReadingHistoryCommand(Guid UserId, string MangaSlug, string ChapterSlug, double ScrollPosition) : IRequest<bool>;
    public record GetReadingHistoryQuery(Guid UserId) : IRequest<List<ReadingHistoryDto>>;
    public record MarkChapterReadCommand(Guid UserId, string MangaSlug, string ChapterSlug) : IRequest<bool>;
    public record GetChaptersReadQuery(Guid UserId, string MangaSlug) : IRequest<List<string>>;

    // Comments & Reports
    public record AddCommentCommand(Guid UserId, string MangaSlug, string Content) : IRequest<CommentDto>;
    public record GetCommentsQuery(string MangaSlug, Guid? CurrentUserId) : IRequest<List<CommentDto>>;
    public record AddReplyCommand(Guid UserId, Guid CommentId, string Content) : IRequest<ReplyDto>;
    public record LikeCommentCommand(Guid UserId, Guid CommentId) : IRequest<bool>;
    public record ReportCommentCommand(Guid UserId, Guid CommentId, string Reason) : IRequest<bool>;

    // Notifications
    public record GetNotificationsQuery(Guid UserId) : IRequest<List<NotificationDto>>;
    public record MarkNotificationAsReadCommand(Guid UserId, Guid NotificationId) : IRequest<bool>;

    #endregion

    #region Handlers

    public class InteractionHandlers :
        IRequestHandler<ToggleFavoriteCommand, bool>,
        IRequestHandler<GetFavoritesQuery, List<FavoriteDto>>,
        IRequestHandler<SaveReadingHistoryCommand, bool>,
        IRequestHandler<GetReadingHistoryQuery, List<ReadingHistoryDto>>,
        IRequestHandler<MarkChapterReadCommand, bool>,
        IRequestHandler<GetChaptersReadQuery, List<string>>,
        IRequestHandler<AddCommentCommand, CommentDto>,
        IRequestHandler<GetCommentsQuery, List<CommentDto>>,
        IRequestHandler<AddReplyCommand, ReplyDto>,
        IRequestHandler<LikeCommentCommand, bool>,
        IRequestHandler<ReportCommentCommand, bool>,
        IRequestHandler<GetNotificationsQuery, List<NotificationDto>>,
        IRequestHandler<MarkNotificationAsReadCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMangaProvider _mangaProvider;

        public InteractionHandlers(IUnitOfWork unitOfWork, IMangaProvider mangaProvider)
        {
            _unitOfWork = unitOfWork;
            _mangaProvider = mangaProvider;
        }

        // Toggle Favorite
        public async Task<bool> Handle(ToggleFavoriteCommand request, CancellationToken cancellationToken)
        {
            var favorite = (await _unitOfWork.Favorites.FindAsync(f => 
                f.UserId == request.UserId && f.MangaSlug == request.MangaSlug)).FirstOrDefault();

            if (favorite != null)
            {
                _unitOfWork.Favorites.Remove(favorite);
                await _unitOfWork.SaveChangesAsync();
                return false; // Removed
            }
            else
            {
                var newFav = new Favorite
                {
                    UserId = request.UserId,
                    MangaSlug = request.MangaSlug
                };
                await _unitOfWork.Favorites.AddAsync(newFav);
                await _unitOfWork.SaveChangesAsync();
                return true; // Added
            }
        }

        // Get Favorites
        public async Task<List<FavoriteDto>> Handle(GetFavoritesQuery request, CancellationToken cancellationToken)
        {
            var favorites = (await _unitOfWork.Favorites.FindAsync(f => f.UserId == request.UserId))
                .OrderByDescending(f => f.CreatedAt)
                .ToList();

            if (!favorites.Any()) return new List<FavoriteDto>();

            // Fetch metadata in parallel using provider (which caches results!)
            var tasks = favorites.Select(async f =>
            {
                try
                {
                    var detail = await _mangaProvider.GetComicDetailAsync(f.MangaSlug);
                    return new FavoriteDto
                    {
                        Id = f.Id,
                        MangaSlug = f.MangaSlug,
                        CreatedAt = f.CreatedAt,
                        Name = detail.Name,
                        ThumbUrl = detail.ThumbUrl,
                        LatestChapter = detail.Chapters.LastOrDefault()?.ChapterName ?? "Chưa có chapter"
                    };
                }
                catch
                {
                    return new FavoriteDto
                    {
                        Id = f.Id,
                        MangaSlug = f.MangaSlug,
                        CreatedAt = f.CreatedAt,
                        Name = f.MangaSlug,
                        ThumbUrl = "",
                        LatestChapter = ""
                    };
                }
            });

            var result = await Task.WhenAll(tasks);
            return result.Where(r => !string.IsNullOrEmpty(r.LatestChapter) && r.LatestChapter != "Chưa có chapter").ToList();
        }

        // Save Reading History
        public async Task<bool> Handle(SaveReadingHistoryCommand request, CancellationToken cancellationToken)
        {
            var history = (await _unitOfWork.ReadingHistories.FindAsync(h => 
                h.UserId == request.UserId && h.MangaSlug == request.MangaSlug)).FirstOrDefault();

            if (history != null)
            {
                history.ChapterSlug = request.ChapterSlug;
                history.ScrollPosition = request.ScrollPosition;
                history.ReadAt = DateTime.UtcNow;
                _unitOfWork.ReadingHistories.Update(history);
            }
            else
            {
                var newHistory = new ReadingHistory
                {
                    UserId = request.UserId,
                    MangaSlug = request.MangaSlug,
                    ChapterSlug = request.ChapterSlug,
                    ScrollPosition = request.ScrollPosition
                };
                await _unitOfWork.ReadingHistories.AddAsync(newHistory);
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        // Get Reading History
        public async Task<List<ReadingHistoryDto>> Handle(GetReadingHistoryQuery request, CancellationToken cancellationToken)
        {
            var histories = (await _unitOfWork.ReadingHistories.FindAsync(h => h.UserId == request.UserId))
                .OrderByDescending(h => h.ReadAt)
                .Take(50) // Max 50 items
                .ToList();

            if (!histories.Any()) return new List<ReadingHistoryDto>();

            var tasks = histories.Select(async h =>
            {
                try
                {
                    var detail = await _mangaProvider.GetComicDetailAsync(h.MangaSlug);
                    return new ReadingHistoryDto
                    {
                        Id = h.Id,
                        MangaSlug = h.MangaSlug,
                        ChapterSlug = h.ChapterSlug,
                        ScrollPosition = h.ScrollPosition,
                        ReadAt = h.ReadAt,
                        MangaName = detail.Name,
                        ThumbUrl = detail.ThumbUrl
                    };
                }
                catch
                {
                    return new ReadingHistoryDto
                    {
                        Id = h.Id,
                        MangaSlug = h.MangaSlug,
                        ChapterSlug = h.ChapterSlug,
                        ScrollPosition = h.ScrollPosition,
                        ReadAt = h.ReadAt,
                        MangaName = h.MangaSlug,
                        ThumbUrl = ""
                    };
                }
            });

            var result = await Task.WhenAll(tasks);
            return result.ToList();
        }

        // Mark Chapter Read
        public async Task<bool> Handle(MarkChapterReadCommand request, CancellationToken cancellationToken)
        {
            var exists = (await _unitOfWork.ChaptersRead.FindAsync(cr => 
                cr.UserId == request.UserId && cr.MangaSlug == request.MangaSlug && cr.ChapterSlug == request.ChapterSlug)).Any();

            if (exists) return true;

            var cr = new ChapterRead
            {
                UserId = request.UserId,
                MangaSlug = request.MangaSlug,
                ChapterSlug = request.ChapterSlug
            };

            await _unitOfWork.ChaptersRead.AddAsync(cr);

            // Award XP & Check Level / Badges
            var user = await _unitOfWork.Users.GetByIdAsync(request.UserId);
            if (user != null)
            {
                user.ExperiencePoints += 10; // +10 XP per chapter read
                user.Level = (user.ExperiencePoints / 100) + 1; // 100 XP per level

                // Badge check
                var totalRead = (await _unitOfWork.ChaptersRead.FindAsync(x => x.UserId == request.UserId)).Count() + 1;
                var badges = string.IsNullOrEmpty(user.Badges) ? new List<string>() : user.Badges.Split(',').ToList();
                
                if (totalRead >= 1 && !badges.Contains("doc-gia-moi"))
                {
                    badges.Add("doc-gia-moi");
                }
                if (totalRead >= 10 && !badges.Contains("doc-gia-tre"))
                {
                    badges.Add("doc-gia-tre");
                }
                if (totalRead >= 50 && !badges.Contains("mot-sach"))
                {
                    badges.Add("mot-sach");
                }

                user.Badges = string.Join(",", badges);
                _unitOfWork.Users.Update(user);
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        // Get Chapters Read
        public async Task<List<string>> Handle(GetChaptersReadQuery request, CancellationToken cancellationToken)
        {
            var list = await _unitOfWork.ChaptersRead.FindAsync(cr => 
                cr.UserId == request.UserId && cr.MangaSlug == request.MangaSlug);
            
            return list.Select(cr => cr.ChapterSlug).ToList();
        }

        // Add Comment
        public async Task<CommentDto> Handle(AddCommentCommand request, CancellationToken cancellationToken)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(request.UserId);
            if (user == null) throw new Exception("User not found.");
            if (user.IsBanned) throw new Exception("Tài khoản của bạn đã bị khóa, không thể thực hiện chức năng này.");

            var comment = new Comment
            {
                UserId = request.UserId,
                MangaSlug = request.MangaSlug,
                Content = request.Content
            };

            await _unitOfWork.Comments.AddAsync(comment);

            // Award XP & Check Level / Badges for commenting
            user.ExperiencePoints += 5; // +5 XP per comment
            user.Level = (user.ExperiencePoints / 100) + 1;

            var totalComments = (await _unitOfWork.Comments.FindAsync(c => c.UserId == request.UserId)).Count() + 1;
            var badges = string.IsNullOrEmpty(user.Badges) ? new List<string>() : user.Badges.Split(',').ToList();

            if (totalComments >= 1 && !badges.Contains("nguoi-phat-ngon"))
            {
                badges.Add("nguoi-phat-ngon");
            }
            if (totalComments >= 10 && !badges.Contains("binh-luan-tich-cuc"))
            {
                badges.Add("binh-luan-tich-cuc");
            }

            user.Badges = string.Join(",", badges);
            _unitOfWork.Users.Update(user);

            await _unitOfWork.SaveChangesAsync();

            return new CommentDto
            {
                Id = comment.Id,
                UserId = comment.UserId,
                Username = user.DisplayName ?? user.Username,
                AvatarUrl = user.AvatarUrl,
                Content = comment.Content,
                CreatedAt = comment.CreatedAt,
                LikesCount = 0,
                IsLiked = false,
                IsHidden = false
            };
        }

        // Get Comments
        public async Task<List<CommentDto>> Handle(GetCommentsQuery request, CancellationToken cancellationToken)
        {
            // Eager load comments users, replies and likes
            var comments = (await _unitOfWork.Comments.FindWithIncludesAsync(
                c => c.MangaSlug == request.MangaSlug && !c.IsHidden,
                c => c.User,
                c => c.CommentLikes,
                c => c.Replies
            )).OrderByDescending(c => c.CreatedAt).ToList();

            if (!comments.Any()) return new List<CommentDto>();

            // Eager load replies users to trigger relationship fix-up
            await _unitOfWork.Replies.FindWithIncludesAsync(r => r.Comment.MangaSlug == request.MangaSlug, r => r.User);

            var result = comments.Select(c => new CommentDto
            {
                Id = c.Id,
                UserId = c.UserId,
                Username = c.User?.DisplayName ?? c.User?.Username ?? "Ẩn danh",
                AvatarUrl = c.User?.AvatarUrl,
                Content = c.Content,
                CreatedAt = c.CreatedAt,
                LikesCount = c.CommentLikes?.Count ?? 0,
                IsLiked = request.CurrentUserId.HasValue && c.CommentLikes != null && c.CommentLikes.Any(l => l.UserId == request.CurrentUserId.Value),
                IsHidden = c.IsHidden,
                Replies = c.Replies?.Select(r => new ReplyDto
                {
                    Id = r.Id,
                    CommentId = r.CommentId,
                    UserId = r.UserId,
                    Username = r.User?.DisplayName ?? r.User?.Username ?? "Ẩn danh",
                    AvatarUrl = r.User?.AvatarUrl,
                    Content = r.Content,
                    CreatedAt = r.CreatedAt
                }).OrderBy(r => r.CreatedAt).ToList() ?? new List<ReplyDto>()
            }).ToList();

            return result;
        }

        // Add Reply
        public async Task<ReplyDto> Handle(AddReplyCommand request, CancellationToken cancellationToken)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(request.UserId);
            if (user == null) throw new Exception("User not found.");
            if (user.IsBanned) throw new Exception("Tài khoản của bạn đã bị khóa, không thể thực hiện chức năng này.");

            var comment = await _unitOfWork.Comments.GetByIdAsync(request.CommentId);
            if (comment == null) throw new Exception("Comment not found.");

            var reply = new Reply
            {
                CommentId = request.CommentId,
                UserId = request.UserId,
                Content = request.Content
            };

            await _unitOfWork.Replies.AddAsync(reply);

            // Award XP & Check Level / Badges for replying
            user.ExperiencePoints += 5; // +5 XP per reply
            user.Level = (user.ExperiencePoints / 100) + 1;

            var totalComments = (await _unitOfWork.Comments.FindAsync(c => c.UserId == request.UserId)).Count() 
                + (await _unitOfWork.Replies.FindAsync(r => r.UserId == request.UserId)).Count() + 1;
            
            var badges = string.IsNullOrEmpty(user.Badges) ? new List<string>() : user.Badges.Split(',').ToList();

            if (totalComments >= 1 && !badges.Contains("nguoi-phat-ngon"))
            {
                badges.Add("nguoi-phat-ngon");
            }
            if (totalComments >= 10 && !badges.Contains("binh-luan-tich-cuc"))
            {
                badges.Add("binh-luan-tich-cuc");
            }

            user.Badges = string.Join(",", badges);
            _unitOfWork.Users.Update(user);

            await _unitOfWork.SaveChangesAsync();

            return new ReplyDto
            {
                Id = reply.Id,
                CommentId = reply.CommentId,
                UserId = reply.UserId,
                Username = user.DisplayName ?? user.Username,
                AvatarUrl = user.AvatarUrl,
                Content = reply.Content,
                CreatedAt = reply.CreatedAt
            };
        }

        // Like Comment
        public async Task<bool> Handle(LikeCommentCommand request, CancellationToken cancellationToken)
        {
            var like = (await _unitOfWork.CommentLikes.FindAsync(l => 
                l.CommentId == request.CommentId && l.UserId == request.UserId)).FirstOrDefault();

            if (like != null)
            {
                _unitOfWork.CommentLikes.Remove(like);
                await _unitOfWork.SaveChangesAsync();
                return false; // Unliked
            }
            else
            {
                var newLike = new CommentLike
                {
                    CommentId = request.CommentId,
                    UserId = request.UserId
                };
                await _unitOfWork.CommentLikes.AddAsync(newLike);
                await _unitOfWork.SaveChangesAsync();
                return true; // Liked
            }
        }

        // Report Comment (Self-Moderation)
        public async Task<bool> Handle(ReportCommentCommand request, CancellationToken cancellationToken)
        {
            var exists = (await _unitOfWork.Reports.FindAsync(rp => 
                rp.CommentId == request.CommentId && rp.UserId == request.UserId)).Any();

            if (exists) throw new Exception("Bạn đã báo cáo bình luận này rồi.");

            var report = new Report
            {
                CommentId = request.CommentId,
                UserId = request.UserId,
                Reason = request.Reason
            };

            await _unitOfWork.Reports.AddAsync(report);
            await _unitOfWork.SaveChangesAsync();

            // Self-moderation: hide comment if reported by 5 or more unique users
            var reportCount = (await _unitOfWork.Reports.FindAsync(rp => rp.CommentId == request.CommentId)).Count();
            if (reportCount >= 5)
            {
                var comment = await _unitOfWork.Comments.GetByIdAsync(request.CommentId);
                if (comment != null)
                {
                    comment.IsHidden = true;
                    _unitOfWork.Comments.Update(comment);
                    await _unitOfWork.SaveChangesAsync();
                }
            }

            return true;
        }

        // Get Notifications
        public async Task<List<NotificationDto>> Handle(GetNotificationsQuery request, CancellationToken cancellationToken)
        {
            var list = (await _unitOfWork.Notifications.FindAsync(n => n.UserId == request.UserId))
                .OrderByDescending(n => n.CreatedAt)
                .Take(20) // Limit to 20 recent notifications
                .Select(n => new NotificationDto
                {
                    Id = n.Id,
                    Title = n.Title,
                    Content = n.Content,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt
                }).ToList();

            return list;
        }

        // Mark Notification As Read
        public async Task<bool> Handle(MarkNotificationAsReadCommand request, CancellationToken cancellationToken)
        {
            var notification = await _unitOfWork.Notifications.GetByIdAsync(request.NotificationId);
            if (notification == null || notification.UserId != request.UserId)
            {
                return false;
            }

            notification.IsRead = true;
            _unitOfWork.Notifications.Update(notification);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    #endregion
}
