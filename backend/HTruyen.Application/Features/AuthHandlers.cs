using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Configuration;
using HTruyen.Domain.Entities;
using HTruyen.Domain.Interfaces;
using HTruyen.Application.DTOs;
using HTruyen.Application.Helpers;

namespace HTruyen.Application.Features
{
    #region Requests

    public record RegisterCommand(string Username, string Email, string Password) : IRequest<UserDto>;

    public record LoginCommand(string UsernameOrEmail, string Password) : IRequest<AuthResponse>;

    public record RefreshTokenCommand(string RefreshToken) : IRequest<AuthResponse>;

    public record LogoutCommand(string RefreshToken) : IRequest<bool>;

    #endregion

    #region Handlers

    public class AuthHandlers : 
        IRequestHandler<RegisterCommand, UserDto>,
        IRequestHandler<LoginCommand, AuthResponse>,
        IRequestHandler<RefreshTokenCommand, AuthResponse>,
        IRequestHandler<LogoutCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IConfiguration _configuration;

        public AuthHandlers(IUnitOfWork unitOfWork, IConfiguration configuration)
        {
            _unitOfWork = unitOfWork;
            _configuration = configuration;
        }

        public async Task<UserDto> Handle(RegisterCommand request, CancellationToken cancellationToken)
        {
            // Check if username already exists
            var existingUser = (await _unitOfWork.Users.FindAsync(u => u.Username == request.Username)).FirstOrDefault();
            if (existingUser != null)
            {
                throw new Exception("Tên tài khoản đã tồn tại.");
            }

            // Check if email already exists
            var existingEmail = (await _unitOfWork.Users.FindAsync(u => u.Email == request.Email)).FirstOrDefault();
            if (existingEmail != null)
            {
                throw new Exception("Email đã được sử dụng.");
            }

            // Get default "User" role
            var userRole = (await _unitOfWork.Roles.FindAsync(r => r.Name == "User")).FirstOrDefault();
            if (userRole == null)
            {
                userRole = new Role { Name = "User" };
                await _unitOfWork.Roles.AddAsync(userRole);
                await _unitOfWork.SaveChangesAsync();
            }

            var user = new User
            {
                Username = request.Username,
                Email = request.Email,
                PasswordHash = SecurityHelper.HashPassword(request.Password),
                AvatarUrl = $"https://api.dicebear.com/7.x/bottts/svg?seed={Uri.EscapeDataString(request.Username)}", // Aesthetic default avatar
                DisplayName = request.Username
            };

            await _unitOfWork.Users.AddAsync(user);

            var link = new UserRole { User = user, Role = userRole };
            await _unitOfWork.UserRoles.AddAsync(link);

            await _unitOfWork.SaveChangesAsync();

            return new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                Role = userRole.Name,
                AvatarUrl = user.AvatarUrl,
                IsBanned = user.IsBanned,
                CreatedAt = user.CreatedAt,
                DisplayName = user.DisplayName,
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

        public async Task<AuthResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            var user = (await _unitOfWork.Users.FindAsync(u => 
                u.Username == request.UsernameOrEmail || u.Email == request.UsernameOrEmail)).FirstOrDefault();

            if (user == null || !SecurityHelper.VerifyPassword(request.Password, user.PasswordHash))
            {
                throw new Exception("Tên đăng nhập hoặc mật khẩu không chính xác.");
            }

            if (user.IsBanned)
            {
                throw new Exception("Tài khoản của bạn đã bị khóa. Vui lòng liên hệ ban quản trị.");
            }

            // Fetch user roles
            var userRoles = await _unitOfWork.UserRoles.FindAsync(ur => ur.UserId == user.Id);
            var roleId = userRoles.FirstOrDefault()?.RoleId;
            var roleName = "User";

            if (roleId.HasValue)
            {
                var role = await _unitOfWork.Roles.GetByIdAsync(roleId.Value);
                if (role != null) roleName = role.Name;
            }

            // Generate tokens
            var secret = _configuration["JwtSettings:Secret"] ?? "DefaultSuperSecretKeyForHTruyen2026Security";
            var issuer = _configuration["JwtSettings:Issuer"] ?? "HTruyenServer";
            var audience = _configuration["JwtSettings:Audience"] ?? "HTruyenClients";
            var expiry = int.Parse(_configuration["JwtSettings:ExpiryMinutes"] ?? "60");

            var accessToken = SecurityHelper.GenerateJwtToken(user.Id.ToString(), user.Username, roleName, secret, issuer, audience, expiry);
            var refreshTokenString = SecurityHelper.GenerateRefreshToken();

            // Save refresh token
            var refreshTokenEntity = new RefreshToken
            {
                UserId = user.Id,
                Token = refreshTokenString,
                ExpiredAt = DateTime.UtcNow.AddDays(7)
            };

            await _unitOfWork.RefreshTokens.AddAsync(refreshTokenEntity);
            
            user.LastLoginAt = DateTime.UtcNow;
            _unitOfWork.Users.Update(user);
            
            await _unitOfWork.SaveChangesAsync();

            return new AuthResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshTokenString,
                User = new UserDto
                {
                    Id = user.Id,
                    Username = user.Username,
                    Email = user.Email,
                    Role = roleName,
                    AvatarUrl = user.AvatarUrl,
                    IsBanned = user.IsBanned,
                    CreatedAt = user.CreatedAt,
                    DisplayName = user.DisplayName,
                    Bio = user.Bio,
                    ReaderOrientation = user.ReaderOrientation,
                    ZenModeDefault = user.ZenModeDefault,
                    AutoNext = user.AutoNext,
                    NotificationEnabled = user.NotificationEnabled,
                    ExperiencePoints = user.ExperiencePoints,
                    Level = user.Level,
                    Badges = user.Badges
                }
            };
        }

        public async Task<AuthResponse> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
        {
            var tokenEntity = (await _unitOfWork.RefreshTokens.FindAsync(rt => rt.Token == request.RefreshToken)).FirstOrDefault();
            if (tokenEntity == null || tokenEntity.ExpiredAt < DateTime.UtcNow)
            {
                throw new Exception("Refresh Token không hợp lệ hoặc đã hết hạn.");
            }

            var user = await _unitOfWork.Users.GetByIdAsync(tokenEntity.UserId);
            if (user == null)
            {
                throw new Exception("Người dùng không tồn tại.");
            }

            if (user.IsBanned)
            {
                throw new Exception("Tài khoản của bạn đã bị khóa. Vui lòng liên hệ ban quản trị.");
            }

            var userRoles = await _unitOfWork.UserRoles.FindAsync(ur => ur.UserId == user.Id);
            var roleId = userRoles.FirstOrDefault()?.RoleId;
            var roleName = "User";

            if (roleId.HasValue)
            {
                var role = await _unitOfWork.Roles.GetByIdAsync(roleId.Value);
                if (role != null) roleName = role.Name;
            }

            var secret = _configuration["JwtSettings:Secret"] ?? "DefaultSuperSecretKeyForHTruyen2026Security";
            var issuer = _configuration["JwtSettings:Issuer"] ?? "HTruyenServer";
            var audience = _configuration["JwtSettings:Audience"] ?? "HTruyenClients";
            var expiry = int.Parse(_configuration["JwtSettings:ExpiryMinutes"] ?? "60");

            var newAccessToken = SecurityHelper.GenerateJwtToken(user.Id.ToString(), user.Username, roleName, secret, issuer, audience, expiry);
            var newRefreshTokenString = SecurityHelper.GenerateRefreshToken();

            // Update refresh token
            _unitOfWork.RefreshTokens.Remove(tokenEntity);

            var newRefreshTokenEntity = new RefreshToken
            {
                UserId = user.Id,
                Token = newRefreshTokenString,
                ExpiredAt = DateTime.UtcNow.AddDays(7)
            };

            await _unitOfWork.RefreshTokens.AddAsync(newRefreshTokenEntity);
            await _unitOfWork.SaveChangesAsync();

            return new AuthResponse
            {
                AccessToken = newAccessToken,
                RefreshToken = newRefreshTokenString,
                User = new UserDto
                {
                    Id = user.Id,
                    Username = user.Username,
                    Email = user.Email,
                    Role = roleName,
                    AvatarUrl = user.AvatarUrl,
                    IsBanned = user.IsBanned,
                    CreatedAt = user.CreatedAt,
                    DisplayName = user.DisplayName,
                    Bio = user.Bio,
                    ReaderOrientation = user.ReaderOrientation,
                    ZenModeDefault = user.ZenModeDefault,
                    AutoNext = user.AutoNext,
                    NotificationEnabled = user.NotificationEnabled,
                    ExperiencePoints = user.ExperiencePoints,
                    Level = user.Level,
                    Badges = user.Badges
                }
            };
        }

        public async Task<bool> Handle(LogoutCommand request, CancellationToken cancellationToken)
        {
            var tokenEntity = (await _unitOfWork.RefreshTokens.FindAsync(rt => rt.Token == request.RefreshToken)).FirstOrDefault();
            if (tokenEntity != null)
            {
                _unitOfWork.RefreshTokens.Remove(tokenEntity);
                await _unitOfWork.SaveChangesAsync();
            }
            return true;
        }
    }

    #endregion
}
