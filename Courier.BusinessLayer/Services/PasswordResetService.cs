using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Security;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

namespace Courier.BusinessLayer.Services
{
    public interface IPasswordResetService
    {
        Task<ServiceResult<ForgotPasswordResponse>> RequestResetAsync(ForgotPasswordRequest request, string? ip = null);
        Task<ServiceResult> ResetAsync(ResetPasswordRequest request, string? ip = null);
    }

    public class PasswordResetService : IPasswordResetService
    {
        private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(1);

        private readonly ApplicationDbContext _db;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ITokenService _tokenService;
        private readonly IActivityLogService _activityLog;

        public PasswordResetService(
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

        public async Task<ServiceResult<ForgotPasswordResponse>> RequestResetAsync(ForgotPasswordRequest request, string? ip = null)
        {
            var email = request.Email.Trim().ToLowerInvariant();
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

            // Do not reveal whether the email exists; respond the same way either way.
            const string genericMessage = "If an account exists for that email, a reset token has been generated.";

            if (user is null)
                return ServiceResult<ForgotPasswordResponse>.Ok(new ForgotPasswordResponse { Message = genericMessage });

            // Invalidate any previously issued, still-active tokens for this user.
            var existing = await _db.PasswordResetTokens
                .Where(t => t.UserId == user.UserId && t.UsedAtUtc == null)
                .ToListAsync();
            foreach (var t in existing)
                t.UsedAtUtc = DateTime.UtcNow;

            var rawToken = _tokenService.CreateRefreshToken(); // reuse the CSPRNG token generator
            var expires = DateTime.UtcNow.Add(TokenLifetime);

            _db.PasswordResetTokens.Add(new PasswordResetToken
            {
                PasswordResetTokenId = Guid.NewGuid(),
                UserId = user.UserId,
                TokenHash = _tokenService.HashToken(rawToken),
                CreatedAtUtc = DateTime.UtcNow,
                ExpiresAtUtc = expires
            });

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("PasswordResetRequested", user.UserId, "Password reset token issued.", ip);

            // The raw token is returned here for testability. In production, email it instead.
            return ServiceResult<ForgotPasswordResponse>.Ok(new ForgotPasswordResponse
            {
                Message = genericMessage,
                ResetToken = rawToken,
                ExpiresAtUtc = expires
            });
        }

        public async Task<ServiceResult> ResetAsync(ResetPasswordRequest request, string? ip = null)
        {
            var email = request.Email.Trim().ToLowerInvariant();
            var tokenHash = _tokenService.HashToken(request.Token);

            var resetToken = await _db.PasswordResetTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash && t.User!.Email == email);

            if (resetToken is null || !resetToken.IsActive || resetToken.User is null)
                return ServiceResult.Fail("Invalid or expired reset token.", ErrorType.Unauthorized);

            _passwordHasher.CreateHash(request.NewPassword, out var hash, out var salt);
            var user = resetToken.User;
            user.PasswordHash = hash;
            user.PasswordSalt = salt;
            user.UpdatedAtUtc = DateTime.UtcNow;

            resetToken.UsedAtUtc = DateTime.UtcNow;

            // Revoke active sessions after a password reset.
            var activeTokens = await _db.RefreshTokens
                .Where(rt => rt.UserId == user.UserId && rt.RevokedAtUtc == null)
                .ToListAsync();
            foreach (var t in activeTokens)
                t.RevokedAtUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("PasswordReset", user.UserId, "Password reset completed.", ip);

            return ServiceResult.Ok();
        }
    }
}
