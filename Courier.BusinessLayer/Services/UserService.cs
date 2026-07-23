using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Security;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

namespace Courier.BusinessLayer.Services
{
    public interface IUserService
    {
        Task<IReadOnlyList<RoleDto>> GetRolesAsync();
        Task<IReadOnlyList<UserDto>> GetAllAsync(int? roleId = null, int page = 1, int pageSize = 50);
        Task<ServiceResult<UserDto>> GetByIdAsync(Guid id);
        Task<ServiceResult<UserDto>> CreateAsync(CreateUserRequest request, Guid actorId, string? ip = null);
        Task<ServiceResult<UserDto>> UpdateAsync(Guid id, UpdateUserRequest request, Guid actorId, string? ip = null);
        Task<ServiceResult<UserDto>> ChangeRoleAsync(Guid id, int roleId, Guid actorId, string? ip = null);
        Task<ServiceResult<UserDto>> SetActiveAsync(Guid id, bool isActive, Guid actorId, string? ip = null);
        Task<ServiceResult> DeleteAsync(Guid id, Guid actorId, string? ip = null);
    }

    public class UserService : IUserService
    {
        private readonly ApplicationDbContext _db;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IActivityLogService _activityLog;

        public UserService(
            ApplicationDbContext db,
            IPasswordHasher passwordHasher,
            IActivityLogService activityLog)
        {
            _db = db;
            _passwordHasher = passwordHasher;
            _activityLog = activityLog;
        }

        public async Task<IReadOnlyList<RoleDto>> GetRolesAsync()
        {
            var roles = await _db.Roles.AsNoTracking().OrderBy(r => r.RoleId).ToListAsync();
            return roles.Select(r => r.ToDto()).ToList();
        }

        public async Task<IReadOnlyList<UserDto>> GetAllAsync(int? roleId = null, int page = 1, int pageSize = 50)
        {
            if (page < 1) page = 1;
            if (pageSize is < 1 or > 200) pageSize = 50;

            var query = _db.Users.Include(u => u.Role).AsNoTracking().AsQueryable();
            if (roleId.HasValue)
                query = query.Where(u => u.RoleId == roleId.Value);

            var users = await query
                .OrderBy(u => u.Username)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return users.Select(u => u.ToDto()).ToList();
        }

        public async Task<ServiceResult<UserDto>> GetByIdAsync(Guid id)
        {
            var user = await _db.Users.Include(u => u.Role).AsNoTracking().FirstOrDefaultAsync(u => u.UserId == id);
            return user is null
                ? ServiceResult<UserDto>.Fail("User not found.", ErrorType.NotFound)
                : ServiceResult<UserDto>.Ok(user.ToDto());
        }

        public async Task<ServiceResult<UserDto>> CreateAsync(CreateUserRequest request, Guid actorId, string? ip = null)
        {
            if (!await _db.Roles.AnyAsync(r => r.RoleId == request.RoleId))
                return ServiceResult<UserDto>.Fail("Specified role does not exist.", ErrorType.Validation);

            var username = request.Username.Trim();
            var email = request.Email.Trim().ToLowerInvariant();

            if (await _db.Users.AnyAsync(u => u.Username == username || u.Email == email))
                return ServiceResult<UserDto>.Fail("Username or email is already taken.", ErrorType.Conflict);

            _passwordHasher.CreateHash(request.Password, out var hash, out var salt);

            var now = DateTime.UtcNow;
            var user = new User
            {
                UserId = Guid.NewGuid(),
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                Username = username,
                Email = email,
                PhoneNumber = request.PhoneNumber?.Trim() ?? string.Empty,
                PasswordHash = hash,
                PasswordSalt = salt,
                IsActive = request.IsActive,
                RoleId = request.RoleId,
                CreateBy = actorId,
                UpdateBy = actorId,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            await _db.Entry(user).Reference(u => u.Role).LoadAsync();
            await _activityLog.LogAsync("UserCreated", actorId, $"Created user '{user.Username}' with role {request.RoleId}.", ip);

            return ServiceResult<UserDto>.Ok(user.ToDto());
        }

        public async Task<ServiceResult<UserDto>> UpdateAsync(Guid id, UpdateUserRequest request, Guid actorId, string? ip = null)
        {
            var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.UserId == id);
            if (user is null)
                return ServiceResult<UserDto>.Fail("User not found.", ErrorType.NotFound);

            if (user.RoleId != request.RoleId && !await _db.Roles.AnyAsync(r => r.RoleId == request.RoleId))
                return ServiceResult<UserDto>.Fail("Specified role does not exist.", ErrorType.Validation);

            user.FirstName = request.FirstName.Trim();
            user.LastName = request.LastName.Trim();
            user.PhoneNumber = request.PhoneNumber?.Trim() ?? string.Empty;
            user.RoleId = request.RoleId;
            user.IsActive = request.IsActive;
            user.UpdateBy = actorId;
            user.UpdatedAtUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await _db.Entry(user).Reference(u => u.Role).LoadAsync();
            await _activityLog.LogAsync("UserUpdated", actorId, $"Updated user '{user.Username}'.", ip);

            return ServiceResult<UserDto>.Ok(user.ToDto());
        }

        public async Task<ServiceResult<UserDto>> ChangeRoleAsync(Guid id, int roleId, Guid actorId, string? ip = null)
        {
            var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.UserId == id);
            if (user is null)
                return ServiceResult<UserDto>.Fail("User not found.", ErrorType.NotFound);

            if (!await _db.Roles.AnyAsync(r => r.RoleId == roleId))
                return ServiceResult<UserDto>.Fail("Specified role does not exist.", ErrorType.Validation);

            user.RoleId = roleId;
            user.UpdateBy = actorId;
            user.UpdatedAtUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await _db.Entry(user).Reference(u => u.Role).LoadAsync();
            await _activityLog.LogAsync("UserRoleChanged", actorId, $"Changed role of '{user.Username}' to {roleId}.", ip);

            return ServiceResult<UserDto>.Ok(user.ToDto());
        }

        public async Task<ServiceResult<UserDto>> SetActiveAsync(Guid id, bool isActive, Guid actorId, string? ip = null)
        {
            var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.UserId == id);
            if (user is null)
                return ServiceResult<UserDto>.Fail("User not found.", ErrorType.NotFound);

            user.IsActive = isActive;
            user.UpdateBy = actorId;
            user.UpdatedAtUtc = DateTime.UtcNow;

            if (!isActive)
            {
                // Deactivating a user revokes their active sessions.
                var activeTokens = await _db.RefreshTokens
                    .Where(rt => rt.UserId == id && rt.RevokedAtUtc == null)
                    .ToListAsync();
                foreach (var t in activeTokens)
                    t.RevokedAtUtc = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync(isActive ? "UserActivated" : "UserDeactivated", actorId, $"Set '{user.Username}' active={isActive}.", ip);

            return ServiceResult<UserDto>.Ok(user.ToDto());
        }

        public async Task<ServiceResult> DeleteAsync(Guid id, Guid actorId, string? ip = null)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == id);
            if (user is null)
                return ServiceResult.Fail("User not found.", ErrorType.NotFound);

            if (user.UserId == actorId)
                return ServiceResult.Fail("You cannot delete your own account.", ErrorType.Validation);

            _db.Users.Remove(user);
            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("UserDeleted", actorId, $"Deleted user '{user.Username}'.", ip);

            return ServiceResult.Ok();
        }
    }
}
