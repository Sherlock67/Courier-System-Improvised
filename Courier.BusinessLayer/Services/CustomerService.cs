using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Security;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

namespace Courier.BusinessLayer.Services
{
    public interface ICustomerService
    {
        Task<ServiceResult<UserDto>> RegisterAsync(CustomerRegisterRequest request, string? ip = null);
        Task<IReadOnlyList<CustomerListItemDto>> SearchAsync(string? query = null, int page = 1, int pageSize = 20);
        Task<ServiceResult<UserDto>> GetByIdAsync(Guid userId);

        // Address book
        Task<IReadOnlyList<AddressDto>> GetAddressesAsync(Guid userId);
        Task<ServiceResult<AddressDto>> GetAddressAsync(Guid userId, Guid addressId);
        Task<ServiceResult<AddressDto>> AddAddressAsync(Guid userId, SaveAddressRequest request, string? ip = null);
        Task<ServiceResult<AddressDto>> UpdateAddressAsync(Guid userId, Guid addressId, SaveAddressRequest request, string? ip = null);
        Task<ServiceResult> DeleteAddressAsync(Guid userId, Guid addressId, string? ip = null);
        Task<ServiceResult> SetDefaultAddressAsync(Guid userId, Guid addressId, string? ip = null);
    }

    public class CustomerService : ICustomerService
    {
        private readonly ApplicationDbContext _db;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IActivityLogService _activityLog;

        public CustomerService(ApplicationDbContext db, IPasswordHasher passwordHasher, IActivityLogService activityLog)
        {
            _db = db;
            _passwordHasher = passwordHasher;
            _activityLog = activityLog;
        }

        public async Task<ServiceResult<UserDto>> RegisterAsync(CustomerRegisterRequest request, string? ip = null)
        {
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
                IsActive = true,
                RoleId = (int)RoleType.Customer,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            await _db.Entry(user).Reference(u => u.Role).LoadAsync();
            await _activityLog.LogAsync("CustomerRegistered", user.UserId, $"Customer '{user.Username}' registered.", ip);

            return ServiceResult<UserDto>.Ok(user.ToDto());
        }

        public async Task<IReadOnlyList<CustomerListItemDto>> SearchAsync(string? query = null, int page = 1, int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize is < 1 or > 200) pageSize = 20;

            var q = _db.Users.AsNoTracking().Where(u => u.RoleId == (int)RoleType.Customer);

            if (!string.IsNullOrWhiteSpace(query))
            {
                var s = query.Trim();
                q = q.Where(u =>
                    u.FirstName.Contains(s) ||
                    u.LastName.Contains(s) ||
                    u.Username.Contains(s) ||
                    u.Email.Contains(s) ||
                    u.PhoneNumber.Contains(s));
            }

            var rows = await q
                .OrderBy(u => u.Username)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new CustomerListItemDto
                {
                    UserId = u.UserId,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Username = u.Username,
                    Email = u.Email,
                    PhoneNumber = u.PhoneNumber,
                    IsActive = u.IsActive,
                    OrderCount = _db.Orders.Count(o => o.CustomerId == u.UserId),
                    AddressCount = _db.CustomerAddresses.Count(a => a.UserId == u.UserId),
                    CreatedAtUtc = u.CreatedAtUtc
                })
                .ToListAsync();

            return rows;
        }

        public async Task<ServiceResult<UserDto>> GetByIdAsync(Guid userId)
        {
            var user = await _db.Users.Include(u => u.Role).AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == userId);
            return user is null
                ? ServiceResult<UserDto>.Fail("Customer not found.", ErrorType.NotFound)
                : ServiceResult<UserDto>.Ok(user.ToDto());
        }

        // ---- Address book ----

        public async Task<IReadOnlyList<AddressDto>> GetAddressesAsync(Guid userId)
        {
            var addresses = await _db.CustomerAddresses.AsNoTracking()
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.IsDefault)
                .ThenBy(a => a.Label)
                .ToListAsync();
            return addresses.Select(a => a.ToDto()).ToList();
        }

        public async Task<ServiceResult<AddressDto>> GetAddressAsync(Guid userId, Guid addressId)
        {
            var address = await _db.CustomerAddresses.AsNoTracking()
                .FirstOrDefaultAsync(a => a.CustomerAddressId == addressId && a.UserId == userId);
            return address is null
                ? ServiceResult<AddressDto>.Fail("Address not found.", ErrorType.NotFound)
                : ServiceResult<AddressDto>.Ok(address.ToDto());
        }

        public async Task<ServiceResult<AddressDto>> AddAddressAsync(Guid userId, SaveAddressRequest request, string? ip = null)
        {
            var now = DateTime.UtcNow;
            var isFirst = !await _db.CustomerAddresses.AnyAsync(a => a.UserId == userId);

            var address = new CustomerAddress
            {
                CustomerAddressId = Guid.NewGuid(),
                UserId = userId,
                Label = request.Label.Trim(),
                ContactName = request.ContactName?.Trim(),
                ContactPhone = request.ContactPhone?.Trim(),
                AddressLine1 = request.AddressLine1.Trim(),
                AddressLine2 = request.AddressLine2?.Trim(),
                City = request.City.Trim(),
                State = request.State?.Trim(),
                PostalCode = request.PostalCode?.Trim(),
                Country = request.Country.Trim(),
                IsDefault = request.IsDefault || isFirst, // first address is default
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            _db.CustomerAddresses.Add(address);

            if (address.IsDefault)
                await ClearOtherDefaultsAsync(userId, address.CustomerAddressId);

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("AddressAdded", userId, $"Address '{address.Label}' added.", ip);

            return ServiceResult<AddressDto>.Ok(address.ToDto());
        }

        public async Task<ServiceResult<AddressDto>> UpdateAddressAsync(Guid userId, Guid addressId, SaveAddressRequest request, string? ip = null)
        {
            var address = await _db.CustomerAddresses
                .FirstOrDefaultAsync(a => a.CustomerAddressId == addressId && a.UserId == userId);
            if (address is null)
                return ServiceResult<AddressDto>.Fail("Address not found.", ErrorType.NotFound);

            address.Label = request.Label.Trim();
            address.ContactName = request.ContactName?.Trim();
            address.ContactPhone = request.ContactPhone?.Trim();
            address.AddressLine1 = request.AddressLine1.Trim();
            address.AddressLine2 = request.AddressLine2?.Trim();
            address.City = request.City.Trim();
            address.State = request.State?.Trim();
            address.PostalCode = request.PostalCode?.Trim();
            address.Country = request.Country.Trim();
            address.IsDefault = request.IsDefault;
            address.UpdatedAtUtc = DateTime.UtcNow;

            if (address.IsDefault)
                await ClearOtherDefaultsAsync(userId, address.CustomerAddressId);

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("AddressUpdated", userId, $"Address '{address.Label}' updated.", ip);

            return ServiceResult<AddressDto>.Ok(address.ToDto());
        }

        public async Task<ServiceResult> DeleteAddressAsync(Guid userId, Guid addressId, string? ip = null)
        {
            var address = await _db.CustomerAddresses
                .FirstOrDefaultAsync(a => a.CustomerAddressId == addressId && a.UserId == userId);
            if (address is null)
                return ServiceResult.Fail("Address not found.", ErrorType.NotFound);

            _db.CustomerAddresses.Remove(address);
            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("AddressDeleted", userId, $"Address '{address.Label}' deleted.", ip);

            return ServiceResult.Ok();
        }

        public async Task<ServiceResult> SetDefaultAddressAsync(Guid userId, Guid addressId, string? ip = null)
        {
            var address = await _db.CustomerAddresses
                .FirstOrDefaultAsync(a => a.CustomerAddressId == addressId && a.UserId == userId);
            if (address is null)
                return ServiceResult.Fail("Address not found.", ErrorType.NotFound);

            address.IsDefault = true;
            address.UpdatedAtUtc = DateTime.UtcNow;
            await ClearOtherDefaultsAsync(userId, addressId);

            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        private async Task ClearOtherDefaultsAsync(Guid userId, Guid keepId)
        {
            var others = await _db.CustomerAddresses
                .Where(a => a.UserId == userId && a.CustomerAddressId != keepId && a.IsDefault)
                .ToListAsync();
            foreach (var a in others)
                a.IsDefault = false;
        }
    }
}
