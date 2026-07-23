using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Security;
using Courier.DataAccessLayer.Data;
using Microsoft.EntityFrameworkCore;

namespace Courier.BusinessLayer.Services
{
    public interface IProfileService
    {
        Task<ServiceResult<UserDto>> GetAsync(Guid userId);
        Task<ServiceResult<UserDto>> UpdateAsync(Guid userId, UpdateProfileRequest request, string? ip = null);
        Task<ServiceResult> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, string? ip = null);
    }

    public class ProfileService : IProfileService
    {
        private readonly ApplicationDbContext _db;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IActivityLogService _activityLog;

        public ProfileService(
            ApplicationDbContext db,
            IPasswordHasher passwordHasher,
            IActivityLogService activityLog)
        {
            _db = db;
            _passwordHasher = passwordHasher;
            _activityLog = activityLog;
        }

        public async Task<ServiceResult<UserDto>> GetAsync(Guid userId)
        {
            var user = await _db.Users
                .Include(u => u.Role)
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == userId);

            return user is null
                ? ServiceResult<UserDto>.Fail("User not found.", ErrorType.NotFound)
                : ServiceResult<UserDto>.Ok(user.ToDto());
        }

        public async Task<ServiceResult<UserDto>> UpdateAsync(Guid userId, UpdateProfileRequest request, string? ip = null)
        {
            var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.UserId == userId);
            if (user is null)
                return ServiceResult<UserDto>.Fail("User not found.", ErrorType.NotFound);

            user.FirstName = request.FirstName.Trim();
            user.LastName = request.LastName.Trim();
            user.PhoneNumber = request.PhoneNumber?.Trim() ?? string.Empty;
            user.UpdatedAtUtc = DateTime.UtcNow;
            user.UpdateBy = userId;

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("ProfileUpdated", userId, "User updated their profile.", ip);

            return ServiceResult<UserDto>.Ok(user.ToDto());
        }

        public async Task<ServiceResult> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, string? ip = null)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user is null)
                return ServiceResult.Fail("User not found.", ErrorType.NotFound);

            if (!_passwordHasher.Verify(request.CurrentPassword, user.PasswordHash, user.PasswordSalt))
                return ServiceResult.Fail("Current password is incorrect.", ErrorType.Unauthorized);

            _passwordHasher.CreateHash(request.NewPassword, out var hash, out var salt);
            user.PasswordHash = hash;
            user.PasswordSalt = salt;
            user.UpdatedAtUtc = DateTime.UtcNow;
            user.UpdateBy = userId;

            // Revoke all active refresh tokens so other sessions must re-authenticate.
            var activeTokens = await _db.RefreshTokens
                .Where(rt => rt.UserId == userId && rt.RevokedAtUtc == null)
                .ToListAsync();
            foreach (var t in activeTokens)
                t.RevokedAtUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("PasswordChanged", userId, "User changed their password.", ip);

            return ServiceResult.Ok();
        }
    }
}
