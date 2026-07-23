using Courier.BusinessLayer.Security;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

namespace Courier.BusinessLayer.Services
{
    /// <summary>
    /// Ensures a bootstrap Admin account exists so the system is usable immediately
    /// after migration. Credentials are configurable via the "Seed:Admin" settings.
    /// </summary>
    public static class DbSeeder
    {
        public static async Task SeedAdminAsync(
            ApplicationDbContext db,
            IPasswordHasher passwordHasher,
            string email = "admin@courier.local",
            string username = "admin",
            string password = "Admin@12345")
        {
            email = email.Trim().ToLowerInvariant();

            if (await db.Users.AnyAsync(u => u.RoleId == (int)RoleType.Admin))
                return; // an admin already exists

            passwordHasher.CreateHash(password, out var hash, out var salt);

            var now = DateTime.UtcNow;
            db.Users.Add(new User
            {
                UserId = Guid.NewGuid(),
                FirstName = "System",
                LastName = "Administrator",
                Username = username,
                Email = email,
                PhoneNumber = string.Empty,
                PasswordHash = hash,
                PasswordSalt = salt,
                IsActive = true,
                RoleId = (int)RoleType.Admin,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });

            await db.SaveChangesAsync();
        }
    }
}
