using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using HTruyen.Domain.Entities;
using HTruyen.Domain.Interfaces;
using HTruyen.Infrastructure.Hubs;

namespace HTruyen.Infrastructure.Jobs
{
    public class MangaJobs
    {
        private readonly IMangaProvider _mangaProvider;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICacheService _cacheService;
        private readonly IHubContext<NotificationHub> _hubContext;

        public MangaJobs(
            IMangaProvider mangaProvider,
            IUnitOfWork unitOfWork,
            ICacheService cacheService,
            IHubContext<NotificationHub> hubContext)
        {
            _mangaProvider = mangaProvider;
            _unitOfWork = unitOfWork;
            _cacheService = cacheService;
            _hubContext = hubContext;
        }

        /// <summary>
        /// Job 1: Quét chương mới mỗi 10 phút
        /// </summary>
        public async Task UpdateChapterJobAsync()
        {
            try
            {
                // 1. Lấy danh sách 24 truyện mới nhất từ API
                var latestComics = await _mangaProvider.GetLatestComicsAsync(1);
                if (latestComics?.Items == null || !latestComics.Items.Any()) return;

                foreach (var item in latestComics.Items)
                {
                    if (string.IsNullOrEmpty(item.Slug) || string.IsNullOrEmpty(item.LatestChapterName)) continue;

                    // 2. Tìm xem có người dùng nào follow truyện này không
                    var followers = (await _unitOfWork.Favorites.FindAsync(f => f.MangaSlug == item.Slug)).ToList();
                    if (!followers.Any()) continue;

                    // 3. Kiểm tra xem chapter này đã được thông báo chưa
                    var cacheKey = $"notified_manga:{item.Slug}";
                    var lastNotifiedChapter = await _cacheService.GetAsync<string>(cacheKey);

                    if (lastNotifiedChapter != item.LatestChapterName)
                    {
                        // Xóa cache chi tiết truyện để đảm bảo người dùng xem được chapter mới
                        await _cacheService.RemoveAsync($"manga:{item.Slug}");
                        await _cacheService.RemoveAsync("latest_manga");

                        // Cập nhật cache trạng thái thông báo
                        await _cacheService.SetAsync(cacheKey, item.LatestChapterName, TimeSpan.FromDays(30));

                        // 4. Tạo thông báo trong DB cho từng follower
                        foreach (var follower in followers)
                        {
                            var notification = new Notification
                            {
                                UserId = follower.UserId,
                                Title = "Chương mới cập nhật!",
                                Content = $"Truyện '{item.Name}' bạn theo dõi vừa cập nhật Chương {item.LatestChapterName}.",
                                IsRead = false,
                                CreatedAt = DateTime.UtcNow
                            };

                            await _unitOfWork.Notifications.AddAsync(notification);

                            // 5. Gửi thông báo realtime qua SignalR Hub
                            await _hubContext.Clients.User(follower.UserId.ToString()).SendAsync("ReceiveNotification", new
                            {
                                id = notification.Id,
                                title = notification.Title,
                                content = notification.Content,
                                slug = item.Slug,
                                chapterName = item.LatestChapterName,
                                createdAt = notification.CreatedAt
                            });
                        }
                    }
                }

                await _unitOfWork.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in UpdateChapterJob: {ex.Message}");
            }
        }

        /// <summary>
        /// Job 2: Tính toán thống kê mỗi đêm lúc 00:00
        /// </summary>
        public async Task CalculateDailyStatsJobAsync()
        {
            try
            {
                // Thống kê Top truyện được follow nhiều nhất
                var favorites = await _unitOfWork.Favorites.GetAllAsync();
                var topFollowed = favorites
                    .GroupBy(f => f.MangaSlug)
                    .Select(g => new { Slug = g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .Take(10)
                    .ToList();

                // Thống kê Top truyện được đọc nhiều nhất
                var histories = await _unitOfWork.ReadingHistories.GetAllAsync();
                var topRead = histories
                    .GroupBy(h => h.MangaSlug)
                    .Select(g => new { Slug = g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .Take(10)
                    .ToList();

                // Lưu các thống kê vào cache Redis để hiển thị trên Dashboard Admin
                await _cacheService.SetAsync("stats:top_followed", topFollowed, TimeSpan.FromDays(1));
                await _cacheService.SetAsync("stats:top_read", topRead, TimeSpan.FromDays(1));
                await _cacheService.SetAsync("stats:total_reads", histories.Count(), TimeSpan.FromDays(1));
                
                var users = await _unitOfWork.Users.GetAllAsync();
                await _cacheService.SetAsync("stats:total_users", users.Count(), TimeSpan.FromDays(1));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in CalculateDailyStatsJob: {ex.Message}");
            }
        }

        /// <summary>
        /// Job 3: Dọn dẹp dữ liệu cũ lúc 00:00 Chủ Nhật
        /// </summary>
        public async Task CleanupSystemDataJobAsync()
        {
            try
            {
                // 1. Xóa Refresh Token hết hạn
                var expiredTokens = (await _unitOfWork.RefreshTokens.FindAsync(rt => rt.ExpiredAt < DateTime.UtcNow)).ToList();
                foreach (var token in expiredTokens)
                {
                    _unitOfWork.RefreshTokens.Remove(token);
                }

                // 2. Giới hạn lịch sử đọc truyện của mỗi user ở mức tối đa 50 bản ghi
                var histories = await _unitOfWork.ReadingHistories.GetAllAsync();
                var userHistories = histories.GroupBy(h => h.UserId);

                foreach (var group in userHistories)
                {
                    var sortedList = group.OrderByDescending(h => h.ReadAt).ToList();
                    if (sortedList.Count > 50)
                    {
                        var itemsToRemove = sortedList.Skip(50);
                        foreach (var history in itemsToRemove)
                        {
                            _unitOfWork.ReadingHistories.Remove(history);
                        }
                    }
                }

                await _unitOfWork.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in CleanupSystemDataJob: {ex.Message}");
            }
        }
    }
}
