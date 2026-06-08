using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using HTruyen.Domain.Interfaces;
using HTruyen.Application.DTOs;
using HTruyen.Domain.Entities;

namespace HTruyen.Application.Features
{
    #region Requests

    public record GetAdminDashboardStatsQuery : IRequest<DashboardStatsDto>;
    public record GetPendingReportsQuery : IRequest<List<ReportDto>>;
    public record ResolveReportCommand(Guid ReportId, string Action) : IRequest<bool>; // Action: Approve (hide comment permanently), Dismiss (keep comment and remove report)
    public record GetAdminUsersQuery(int Page, string Keyword) : IRequest<PagedResult<UserDto>>;
    public record ResolveUserRoleCommand(Guid UserId, string NewRole) : IRequest<bool>;
    public record ToggleUserBanCommand(Guid UserId) : IRequest<bool>;
    public record TriggerMangaSyncCommand : IRequest<bool>;

    #endregion

    #region Handlers

    public class DashboardHandlers :
        IRequestHandler<GetAdminDashboardStatsQuery, DashboardStatsDto>,
        IRequestHandler<GetPendingReportsQuery, List<ReportDto>>,
        IRequestHandler<ResolveReportCommand, bool>,
        IRequestHandler<GetAdminUsersQuery, PagedResult<UserDto>>,
        IRequestHandler<ResolveUserRoleCommand, bool>,
        IRequestHandler<ToggleUserBanCommand, bool>,
        IRequestHandler<TriggerMangaSyncCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICacheService _cacheService;
        private readonly IMangaProvider _mangaProvider;
        private readonly IBackgroundJobService _backgroundJobService;

        public DashboardHandlers(IUnitOfWork unitOfWork, ICacheService cacheService, IMangaProvider mangaProvider, IBackgroundJobService backgroundJobService)
        {
            _unitOfWork = unitOfWork;
            _cacheService = cacheService;
            _mangaProvider = mangaProvider;
            _backgroundJobService = backgroundJobService;
        }

        public async Task<DashboardStatsDto> Handle(GetAdminDashboardStatsQuery request, CancellationToken cancellationToken)
        {
            // Try to load cached values
            var cachedUsers = await _cacheService.GetAsync<int?>("stats:total_users");
            var cachedReads = await _cacheService.GetAsync<int?>("stats:total_reads");

            int totalUsers = cachedUsers ?? (await _unitOfWork.Users.GetAllAsync()).Count();
            int totalReads = cachedReads ?? (await _unitOfWork.ReadingHistories.GetAllAsync()).Count();
            int totalComments = (await _unitOfWork.Comments.GetAllAsync()).Count();

            // Load raw slug stats
            var rawFollowedSlugs = await _cacheService.GetAsync<List<RawStatItem>>("stats:top_followed");
            var rawReadSlugs = await _cacheService.GetAsync<List<RawStatItem>>("stats:top_read");

            // Fallbacks if not calculated by background job yet
            if (rawFollowedSlugs == null)
            {
                var favorites = await _unitOfWork.Favorites.GetAllAsync();
                rawFollowedSlugs = favorites
                    .GroupBy(f => f.MangaSlug)
                    .Select(g => new RawStatItem { Slug = g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .Take(5)
                    .ToList();
            }

            if (rawReadSlugs == null)
            {
                var histories = await _unitOfWork.ReadingHistories.GetAllAsync();
                rawReadSlugs = histories
                    .GroupBy(h => h.MangaSlug)
                    .Select(g => new RawStatItem { Slug = g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .Take(5)
                    .ToList();
            }

            // Populate manga names in parallel
            var topFollowed = await PopulateMangaNamesAsync(rawFollowedSlugs);
            var topRead = await PopulateMangaNamesAsync(rawReadSlugs);

            return new DashboardStatsDto
            {
                TotalUsers = totalUsers,
                TotalReads = totalReads,
                TotalComments = totalComments,
                TopFollowed = topFollowed,
                TopRead = topRead
            };
        }

        public async Task<List<ReportDto>> Handle(GetPendingReportsQuery request, CancellationToken cancellationToken)
        {
            // Get reports with status Pending
            var reports = (await _unitOfWork.Reports.FindWithIncludesAsync(
                rp => rp.Status == "Pending",
                rp => rp.Comment,
                rp => rp.User
            )).OrderByDescending(r => r.CreatedAt).ToList();

            if (!reports.Any()) return new List<ReportDto>();

            // Eager load comment users
            await _unitOfWork.Comments.FindWithIncludesAsync(c => c.Reports.Any(r => r.Status == "Pending"), c => c.User);

            return reports.Select(r => new ReportDto
            {
                Id = r.Id,
                CommentId = r.CommentId,
                CommentContent = r.Comment?.Content ?? "[Bình luận đã bị xóa]",
                ReportedBy = r.User?.Username ?? "Ẩn danh",
                Reason = r.Reason,
                Status = r.Status,
                CreatedAt = r.CreatedAt
            }).ToList();
        }

        public async Task<bool> Handle(ResolveReportCommand request, CancellationToken cancellationToken)
        {
            var report = await _unitOfWork.Reports.GetByIdAsync(request.ReportId);
            if (report == null) throw new Exception("Không tìm thấy báo cáo.");

            var comment = await _unitOfWork.Comments.GetByIdAsync(report.CommentId);

            if (request.Action.Equals("Approve", StringComparison.OrdinalIgnoreCase))
            {
                // Approve report: keep comment hidden (or delete it), resolve report
                report.Status = "Resolved";
                if (comment != null)
                {
                    comment.IsHidden = true; // Make it permanent hidden
                    _unitOfWork.Comments.Update(comment);
                }
            }
            else if (request.Action.Equals("Dismiss", StringComparison.OrdinalIgnoreCase))
            {
                // Dismiss report: resolve report and restore comment visibility
                report.Status = "Dismissed";
                if (comment != null)
                {
                    comment.IsHidden = false; // Restore visibility
                    _unitOfWork.Comments.Update(comment);
                }

                // Delete all other reports for this comment to clear it
                var siblingReports = await _unitOfWork.Reports.FindAsync(r => r.CommentId == report.CommentId);
                foreach (var sibling in siblingReports)
                {
                    sibling.Status = "Dismissed";
                    _unitOfWork.Reports.Update(sibling);
                }
            }

            _unitOfWork.Reports.Update(report);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        private async Task<List<MangaStatItem>> PopulateMangaNamesAsync(List<RawStatItem> rawItems)
        {
            if (rawItems == null || !rawItems.Any()) return new List<MangaStatItem>();

            var tasks = rawItems.Select(async item =>
            {
                try
                {
                    var detail = await _mangaProvider.GetComicDetailAsync(item.Slug);
                    return new MangaStatItem
                    {
                        Slug = item.Slug,
                        Name = detail.Name,
                        Count = item.Count
                    };
                }
                catch
                {
                    return new MangaStatItem
                    {
                        Slug = item.Slug,
                        Name = item.Slug,
                        Count = item.Count
                    };
                }
            });

            var result = await Task.WhenAll(tasks);
            return result.ToList();
        }

        public async Task<PagedResult<UserDto>> Handle(GetAdminUsersQuery request, CancellationToken cancellationToken)
        {
            var query = await _unitOfWork.Users.FindWithIncludesAsync(u => true, u => u.UserRoles);
            
            if (!string.IsNullOrEmpty(request.Keyword))
            {
                var kw = request.Keyword.ToLower();
                query = query.Where(u => u.Username.ToLower().Contains(kw) || u.Email.ToLower().Contains(kw));
            }

            var totalItems = query.Count();
            var pageSize = 10;
            var totalPages = (int)Math.Ceiling((double)totalItems / pageSize);
            var items = query
                .OrderByDescending(u => u.CreatedAt)
                .Skip((request.Page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var userDtos = new List<UserDto>();
            foreach (var user in items)
            {
                var roleName = "User";
                var roleLink = user.UserRoles.FirstOrDefault();
                if (roleLink != null)
                {
                    var role = await _unitOfWork.Roles.GetByIdAsync(roleLink.RoleId);
                    if (role != null) roleName = role.Name;
                }

                userDtos.Add(new UserDto
                {
                    Id = user.Id,
                    Username = user.Username,
                    Email = user.Email,
                    Role = roleName,
                    AvatarUrl = user.AvatarUrl,
                    IsBanned = user.IsBanned,
                    CreatedAt = user.CreatedAt
                });
            }

            return new PagedResult<UserDto>
            {
                Items = userDtos,
                TotalItems = totalItems,
                CurrentPage = request.Page,
                TotalPages = totalPages == 0 ? 1 : totalPages
            };
        }

        public async Task<bool> Handle(ResolveUserRoleCommand request, CancellationToken cancellationToken)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(request.UserId);
            if (user == null) throw new Exception("Không tìm thấy người dùng.");
            
            if (user.Username == "admin" && !request.NewRole.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                throw new Exception("Không thể thay đổi quyền của tài khoản admin tối cao.");
            }

            var roleName = request.NewRole;
            var role = (await _unitOfWork.Roles.FindAsync(r => r.Name == roleName)).FirstOrDefault();
            if (role == null) throw new Exception("Quyền hạn không hợp lệ.");

            var existingRoles = await _unitOfWork.UserRoles.FindAsync(ur => ur.UserId == user.Id);
            foreach (var userRole in existingRoles)
            {
                _unitOfWork.UserRoles.Remove(userRole);
            }

            var newLink = new UserRole
            {
                UserId = user.Id,
                RoleId = role.Id
            };
            await _unitOfWork.UserRoles.AddAsync(newLink);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> Handle(ToggleUserBanCommand request, CancellationToken cancellationToken)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(request.UserId);
            if (user == null) throw new Exception("Không tìm thấy người dùng.");

            if (user.Username == "admin")
            {
                throw new Exception("Không thể khóa tài khoản admin tối cao.");
            }

            user.IsBanned = !user.IsBanned;
            _unitOfWork.Users.Update(user);

            if (user.IsBanned)
            {
                var tokens = await _unitOfWork.RefreshTokens.FindAsync(rt => rt.UserId == user.Id);
                foreach (var token in tokens)
                {
                    _unitOfWork.RefreshTokens.Remove(token);
                }
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> Handle(TriggerMangaSyncCommand request, CancellationToken cancellationToken)
        {
            _backgroundJobService.TriggerMangaSync();
            return await Task.FromResult(true);
        }

        // Helper class for deserializing cached raw stats
        public class RawStatItem
        {
            public string Slug { get; set; } = string.Empty;
            public int Count { get; set; }
        }
    }

    #endregion
}
