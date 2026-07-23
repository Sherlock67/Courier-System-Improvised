using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Security;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

namespace Courier.BusinessLayer.Services
{
    public interface IAuthService
    {
        Task<ServiceResult<AuthResponse>> RegisterAsync(RegisterRequest request, string? ip = null);
        Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request, string? ip = null);
        Task<ServiceResult<AuthResponse>> RefreshAsync(string refreshToken, string? ip = null);
        Task<ServiceResult> LogoutAsync(string refreshToken, Guid userId, string? ip = null);
    }

    public class AuthService : IAuthService
    {
        // How long a refresh token remains valid.
        private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);

        private readonly ApplicationDbContext _db;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ITokenService _tokenService;
        private readonly IActivityLogService _activityLog;

        public AuthService(
            ApplicationDbContext db,
            IPasswordHasher passwordHasher,
            ITokenService tokenService,
            IActivityLogService activityLog)
        {
            _db = db;
            _passwordHasher = passwordHasher;
            _tokenService = tokenService;
            _activityLog = activityLog;
        }

        public async Task<ServiceResult<AuthResponse>> RegisterAsync(RegisterRequest request, string? ip = null)
        {
            var normalizedUsername = request.Username.Trim();
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();

            var exists = await _db.Users.AnyAsync(u =>
                u.Username == normalizedUsername || u.Email == normalizedEmail);

            if (exists)
                return ServiceResult<AuthResponse>.Fail("Username or email is already taken.", ErrorType.Conflict);

            _passwordHasher.CreateHash(request.Password, out var hash, out var salt);

            var now = DateTime.UtcNow;
            var user = new User
            {
                UserId = Guid.NewGuid(),
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                Username = normalizedUsername,
                Email = normalizedEmail,
                PhoneNumber = request.PhoneNumber?.Trim() ?? string.Empty,
                PasswordHash = hash,
                PasswordSalt = salt,
                IsActive = true,
                RoleId = (int)RoleType.Customer, // public sign-ups are customers
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            await _db.Entry(user).Reference(u => u.Role).LoadAsync();
            await _activityLog.LogAsync("Register", user.UserId, $"User '{user.Username}' registered.", ip);

            var response = await IssueTokensAsync(user, ip);
            return ServiceResult<AuthResponse>.Ok(response);
        }

        public async Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request, string? ip = null)
        {
            var identifier = request.UsernameOrEmail.Trim();
            var identifierLower = identifier.ToLowerInvariant();

            var user = await _db.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Username == identifier || u.Email == identifierLower);

            if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash, user.PasswordSalt))
            {
                await _activityLog.LogAsync("LoginFailed", user?.UserId, $"Failed login for '{identifier}'.", ip);
                return ServiceResult<AuthResponse>.Fail("Invalid credentials.", ErrorType.Unauthorized);
            }

            if (!user.IsActive)
                return ServiceResult<AuthResponse>.Fail("Account is deactivated.", ErrorType.Unauthorized);

            await _activityLog.LogAsync("Login", user.UserId, $"User '{user.Username}' logged in.", ip);

            var response = await IssueTokensAsync(user, ip);
            return ServiceResult<AuthResponse>.Ok(response);
        }

        public async Task<ServiceResult<AuthResponse>> RefreshAsync(string refreshToken, string? ip = null)
        {
            var tokenHash = _tokenService.HashToken(refreshToken);

            var stored = await _db.RefreshTokens
                .Include(rt => rt.User)
                .ThenInclude(u => u!.Role)
                .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash);

            if (stored is null || !stored.IsActive || stored.User is null)
                return ServiceResult<AuthResponse>.Fail("Invalid or expired refresh token.", ErrorType.Unauthorized);

            if (!stored.User.IsActive)
                return ServiceResult<AuthResponse>.Fail("Account is deactivated.", ErrorType.Unauthorized);

            // Rotate: revoke the presented token and issue a fresh pair.
            stored.RevokedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            var response = await IssueTokensAsync(stored.User, ip);
            return ServiceResult<AuthResponse>.Ok(response);
        }

        public async Task<ServiceResult> LogoutAsync(string refreshToken, Guid userId, string? ip = null)
        {
            var tokenHash = _tokenService.HashToken(refreshToken);

            var stored = await _db.RefreshTokens
                .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash && rt.UserId == userId);

            if (stored is not null && stored.RevokedAtUtc == null)
            {
                stored.RevokedAtUtc = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }

            await _activityLog.LogAsync("Logout", userId, "User logged out.", ip);
            return ServiceResult.Ok();
        }

        private async Task<AuthResponse> IssueTokensAsync(User user, string? ip)
        {
            var (accessToken, expiresAtUtc) = _tokenService.CreateAccessToken(user);
            var rawRefresh = _tokenService.CreateRefreshToken();

            var refreshEntity = new RefreshToken
            {
                RefreshTokenId = Guid.NewGuid(),
                UserId = user.UserId,
                TokenHash = _tokenService.HashToken(rawRefresh),
                CreatedAtUtc = DateTime.UtcNow,
                ExpiresAtUtc = DateTime.UtcNow.Add(RefreshTokenLifetime)
            };

            _db.RefreshTokens.Add(refreshEntity);
            await _db.SaveChangesAsync();

            return new AuthResponse
            {
                AccessToken = accessToken,
                RefreshToken = rawRefresh,
                ExpiresAtUtc = expiresAtUtc,
                User = user.ToDto()
            };
        }
    }
}
