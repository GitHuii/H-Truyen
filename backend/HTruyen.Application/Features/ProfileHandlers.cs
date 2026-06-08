using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using HTruyen.Domain.Entities;
using HTruyen.Domain.Interfaces;
using HTruyen.Application.DTOs;
using HTruyen.Application.Helpers;

namespace HTruyen.Application.Features
{
    #region Requests

    public record GetProfileQuery(Guid UserId) : IRequest<UserDto>;

    public record UpdateProfileCommand(Guid UserId, string? DisplayName, string? AvatarUrl, string? Bio) : IRequest<UserDto>;

    public record UpdatePreferencesCommand(
        Guid UserId, 
        string ReaderOrientation, 
        bool ZenModeDefault, 
        bool AutoNext, 
        bool NotificationEnabled) : IRequest<UserDto>;

    public record ChangePasswordCommand(Guid UserId, string CurrentPassword, string NewPassword) : IRequest<bool>;

    public record RevokeSessionsCommand(Guid UserId, string CurrentRefreshToken) : IRequest<bool>;

    public record DeleteHistoryCommand(Guid UserId, string? MangaSlug) : IRequest<bool>;

    public record GetCommentHistoryQuery(Guid UserId) : IRequest<List<UserCommentDto>>;

    #endregion

    #region Handlers

    public class ProfileHandlers :
        IRequestHandler<GetProfileQuery, UserDto>,
        IRequestHandler<UpdateProfileCommand, UserDto>,
        IRequestHandler<UpdatePreferencesCommand, UserDto>,
        IRequestHandler<ChangePasswordCommand, bool>,
        IRequestHandler<RevokeSessionsCommand, bool>,
        IRequestHandler<DeleteHistoryCommand, bool>,
        IRequestHandler<GetCommentHistoryQuery, List<UserCommentDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMangaProvider _mangaProvider;

        public ProfileHandlers(IUnitOfWork unitOfWork, IMangaProvider mangaProvider)
        {
            _unitOfWork = unitOfWork;
            _mangaProvider = mangaProvider;
        }

        private async Task<UserDto> MapToUserDtoAsync(User user)
        {
            var userRoles = await _unitOfWork.UserRoles.FindAsync(ur => ur.UserId == user.Id);
            var roleId = userRoles.FirstOrDefault()?.RoleId;
            var roleName = "User";

            if (roleId.HasValue)
            {
                var role = await _unitOfWork.Roles.GetByIdAsync(roleId.Value);
                if (role != null) roleName = role.Name;
            }

            return new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                Role = roleName,
                AvatarUrl = user.AvatarUrl,
                IsBanned = user.IsBanned,
                CreatedAt = user.CreatedAt,
                DisplayName = user.DisplayName ?? user.Username,
                Bio = user.Bio,
                ReaderOrientation = user.ReaderOrientation,
                ZenModeDefault = user.ZenModeDefault,
                AutoNext = user.AutoNext,
                NotificationEnabled = user.NotificationEnabled,
                ExperiencePoints = user.ExperiencePoints,
                Level = user.Level,
                Badges = user.Badges
            };
        }

        public async Task<UserDto> Handle(GetProfileQuery request, CancellationToken cancellationToken)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(request.UserId);
            if (user == null) throw new Exception("User not found.");

            return await MapToUserDtoAsync(user);
        }

        public async Task<UserDto> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(request.UserId);
            if (user == null) throw new Exception("User not found.");

            if (!string.IsNullOrEmpty(request.DisplayName))
            {
                user.DisplayName = request.DisplayName.Trim();
            }
            if (!string.IsNullOrEmpty(request.AvatarUrl))
            {
                user.AvatarUrl = request.AvatarUrl;
            }
            user.Bio = request.Bio?.Trim();

            _unitOfWork.Users.Update(user);
            await _unitOfWork.SaveChangesAsync();

            return await MapToUserDtoAsync(user);
        }

        public async Task<UserDto> Handle(UpdatePreferencesCommand request, CancellationToken cancellationToken)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(request.UserId);
            if (user == null) throw new Exception("User not found.");

            user.ReaderOrientation = request.ReaderOrientation;
            user.ZenModeDefault = request.ZenModeDefault;
            user.AutoNext = request.AutoNext;
            user.NotificationEnabled = request.NotificationEnabled;

            _unitOfWork.Users.Update(user);
            await _unitOfWork.SaveChangesAsync();

            return await MapToUserDtoAsync(user);
        }

        public async Task<bool> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(request.UserId);
            if (user == null) throw new Exception("User not found.");

            if (!SecurityHelper.VerifyPassword(request.CurrentPassword, user.PasswordHash))
            {
                throw new Exception("Mật khẩu hiện tại không chính xác.");
            }

            user.PasswordHash = SecurityHelper.HashPassword(request.NewPassword);
            _unitOfWork.Users.Update(user);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<bool> Handle(RevokeSessionsCommand request, CancellationToken cancellationToken)
        {
            var tokens = await _unitOfWork.RefreshTokens.FindAsync(rt => rt.UserId == request.UserId);
            
            foreach (var token in tokens)
            {
                if (token.Token != request.CurrentRefreshToken)
                {
                    _unitOfWork.RefreshTokens.Remove(token);
                }
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> Handle(DeleteHistoryCommand request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(request.MangaSlug))
            {
                var histories = await _unitOfWork.ReadingHistories.FindAsync(h => h.UserId == request.UserId);
                foreach (var h in histories)
                {
                    _unitOfWork.ReadingHistories.Remove(h);
                }
            }
            else
            {
                var histories = await _unitOfWork.ReadingHistories.FindAsync(h => h.UserId == request.UserId && h.MangaSlug == request.MangaSlug);
                foreach (var h in histories)
                {
                    _unitOfWork.ReadingHistories.Remove(h);
                }
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<List<UserCommentDto>> Handle(GetCommentHistoryQuery request, CancellationToken cancellationToken)
        {
            var comments = (await _unitOfWork.Comments.FindAsync(c => c.UserId == request.UserId))
                .OrderByDescending(c => c.CreatedAt)
                .ToList();

            if (!comments.Any()) return new List<UserCommentDto>();

            var tasks = comments.Select(async c =>
            {
                string mangaName = c.MangaSlug;
                try
                {
                    var detail = await _mangaProvider.GetComicDetailAsync(c.MangaSlug);
                    if (detail != null)
                    {
                        mangaName = detail.Name;
                    }
                }
                catch
                {
                }

                return new UserCommentDto
                {
                    Id = c.Id,
                    Content = c.Content,
                    MangaSlug = c.MangaSlug,
                    MangaName = mangaName,
                    CreatedAt = c.CreatedAt
                };
            });

            var result = await Task.WhenAll(tasks);
            return result.ToList();
        }
    }

    #endregion
}
