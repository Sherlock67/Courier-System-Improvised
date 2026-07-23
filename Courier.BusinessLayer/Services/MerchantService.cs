using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Security;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

namespace Courier.BusinessLayer.Services
{
    public interface IMerchantService
    {
        Task<ServiceResult<MerchantDto>> RegisterAsync(MerchantRegisterRequest request, string? ip = null);
        Task<ServiceResult<MerchantDto>> GetByUserIdAsync(Guid userId);
        Task<ServiceResult<MerchantDto>> GetByIdAsync(Guid merchantId);
        Task<ServiceResult<MerchantDto>> UpdateAsync(Guid userId, UpdateMerchantRequest request, string? ip = null);
        Task<IReadOnlyList<MerchantDto>> ListAsync(string? search = null, int page = 1, int pageSize = 20);
    }

    public class MerchantService : IMerchantService
    {
        private readonly ApplicationDbContext _db;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IActivityLogService _activityLog;

        public MerchantService(ApplicationDbContext db, IPasswordHasher passwordHasher, IActivityLogService activityLog)
        {
            _db = db;
            _passwordHasher = passwordHasher;
            _activityLog = activityLog;
        }

        public async Task<ServiceResult<MerchantDto>> RegisterAsync(MerchantRegisterRequest request, string? ip = null)
        {
            var username = request.Username.Trim();
            var email = request.Email.Trim().ToLowerInvariant();

            if (await _db.Users.AnyAsync(u => u.Username == username || u.Email == email))
                return ServiceResult<MerchantDto>.Fail("Username or email is already taken.", ErrorType.Conflict);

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
                IsActive = true,
                RoleId = (int)RoleType.Merchant,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            var merchant = new Merchant
            {
                MerchantId = Guid.NewGuid(),
                UserId = user.UserId,
                BusinessName = request.BusinessName.Trim(),
                ContactPerson = request.ContactPerson?.Trim(),
                BusinessEmail = request.BusinessEmail?.Trim().ToLowerInvariant(),
                BusinessPhone = request.BusinessPhone?.Trim(),
                BusinessAddress = request.BusinessAddress?.Trim(),
                IsApproved = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            _db.Users.Add(user);
            _db.Merchants.Add(merchant);
            await _db.SaveChangesAsync();

            merchant.User = user;
            await _activityLog.LogAsync("MerchantRegistered", user.UserId, $"Merchant '{merchant.BusinessName}' registered.", ip);

            return ServiceResult<MerchantDto>.Ok(merchant.ToDto());
        }

        public async Task<ServiceResult<MerchantDto>> GetByUserIdAsync(Guid userId)
        {
            var merchant = await _db.Merchants.Include(m => m.User).AsNoTracking()
                .FirstOrDefaultAsync(m => m.UserId == userId);
            return merchant is null
                ? ServiceResult<MerchantDto>.Fail("Merchant profile not found.", ErrorType.NotFound)
                : ServiceResult<MerchantDto>.Ok(merchant.ToDto());
        }

        public async Task<ServiceResult<MerchantDto>> GetByIdAsync(Guid merchantId)
        {
            var merchant = await _db.Merchants.Include(m => m.User).AsNoTracking()
                .FirstOrDefaultAsync(m => m.MerchantId == merchantId);
            return merchant is null
                ? ServiceResult<MerchantDto>.Fail("Merchant not found.", ErrorType.NotFound)
                : ServiceResult<MerchantDto>.Ok(merchant.ToDto());
        }

        public async Task<ServiceResult<MerchantDto>> UpdateAsync(Guid userId, UpdateMerchantRequest request, string? ip = null)
        {
            var merchant = await _db.Merchants.Include(m => m.User).FirstOrDefaultAsync(m => m.UserId == userId);
            if (merchant is null)
                return ServiceResult<MerchantDto>.Fail("Merchant profile not found.", ErrorType.NotFound);

            merchant.BusinessName = request.BusinessName.Trim();
            merchant.ContactPerson = request.ContactPerson?.Trim();
            merchant.BusinessEmail = request.BusinessEmail?.Trim().ToLowerInvariant();
            merchant.BusinessPhone = request.BusinessPhone?.Trim();
            merchant.BusinessAddress = request.BusinessAddress?.Trim();
            merchant.UpdatedAtUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("MerchantUpdated", userId, $"Merchant '{merchant.BusinessName}' updated.", ip);

            return ServiceResult<MerchantDto>.Ok(merchant.ToDto());
        }

        public async Task<IReadOnlyList<MerchantDto>> ListAsync(string? search = null, int page = 1, int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize is < 1 or > 200) pageSize = 20;

            var query = _db.Merchants.Include(m => m.User).AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(m =>
                    m.BusinessName.Contains(s) ||
                    (m.User != null && (m.User.Username.Contains(s) || m.User.Email.Contains(s))));
            }

            var merchants = await query
                .OrderBy(m => m.BusinessName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return merchants.Select(m => m.ToDto()).ToList();
        }
    }
}
