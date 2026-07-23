using Courier.BusinessLayer.Security;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

namespace Courier.BusinessLayer.Services
{
    /// <summary>
    /// Seeds a ready-to-explore dataset (roles, one account per key role, and a few
    /// addresses/orders) so the app is usable immediately when running against the
    /// in-memory database — no SQL Server required. Safe to call repeatedly.
    /// </summary>
    public static class DevDataSeeder
    {
        // Well-known demo passwords (development only).
        public const string AdminLogin = "admin";
        public const string AdminPassword = "Admin@12345";
        public const string CustomerLogin = "customer";
        public const string CustomerPassword = "Customer@12345";
        public const string MerchantLogin = "merchant";
        public const string MerchantPassword = "Merchant@12345";

        public static async Task SeedAsync(ApplicationDbContext db, IPasswordHasher hasher)
        {
            await EnsureRolesAsync(db);

            if (await db.Users.AnyAsync())
                return; // already populated

            var now = DateTime.UtcNow;

            User NewUser(string first, string last, string username, string email, string password, RoleType role)
            {
                hasher.CreateHash(password, out var hash, out var salt);
                return new User
                {
                    UserId = Guid.NewGuid(),
                    FirstName = first,
                    LastName = last,
                    Username = username,
                    Email = email.ToLowerInvariant(),
                    PhoneNumber = "01700000000",
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    IsActive = true,
                    RoleId = (int)role,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                };
            }

            var admin = NewUser("System", "Administrator", AdminLogin, "admin@courier.local", AdminPassword, RoleType.Admin);
            var customer = NewUser("Cathy", "Customer", CustomerLogin, "customer@courier.local", CustomerPassword, RoleType.Customer);
            var merchantUser = NewUser("Mark", "Merchant", MerchantLogin, "merchant@courier.local", MerchantPassword, RoleType.Merchant);
            db.Users.AddRange(admin, customer, merchantUser);

            var merchant = new Merchant
            {
                MerchantId = Guid.NewGuid(),
                UserId = merchantUser.UserId,
                BusinessName = "Acme Supplies",
                ContactPerson = "Mark Merchant",
                BusinessEmail = "sales@acme.test",
                BusinessPhone = "0123456789",
                BusinessAddress = "12 Trade Street, Dhaka",
                IsApproved = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            db.Merchants.Add(merchant);

            db.CustomerAddresses.AddRange(
                new CustomerAddress
                {
                    CustomerAddressId = Guid.NewGuid(),
                    UserId = customer.UserId,
                    Label = "Home",
                    ContactName = "Cathy Customer",
                    ContactPhone = "01711111111",
                    AddressLine1 = "45 Green Road",
                    City = "Dhaka",
                    State = "Dhaka",
                    PostalCode = "1205",
                    Country = "Bangladesh",
                    IsDefault = true,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                },
                new CustomerAddress
                {
                    CustomerAddressId = Guid.NewGuid(),
                    UserId = customer.UserId,
                    Label = "Office",
                    ContactName = "Cathy Customer",
                    ContactPhone = "01722222222",
                    AddressLine1 = "9 Business Avenue",
                    City = "Dhaka",
                    Country = "Bangladesh",
                    IsDefault = false,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                });

            db.Orders.AddRange(
                new Order
                {
                    OrderId = Guid.NewGuid(),
                    OrderNumber = "ORD-SAMPLE-0001",
                    CustomerId = customer.UserId,
                    MerchantId = null,
                    RecipientName = "Cathy Customer",
                    RecipientPhone = "01711111111",
                    DeliveryAddress = "45 Green Road, Dhaka, Bangladesh",
                    ItemDescription = "Books",
                    Amount = 1200m,
                    CodAmount = 1200m,
                    Status = OrderStatus.Delivered,
                    CreatedAtUtc = now.AddDays(-6),
                    UpdatedAtUtc = now.AddDays(-4)
                },
                new Order
                {
                    OrderId = Guid.NewGuid(),
                    OrderNumber = "ORD-SAMPLE-0002",
                    CustomerId = customer.UserId,
                    MerchantId = merchant.MerchantId,
                    RecipientName = "Cathy Customer",
                    RecipientPhone = "01711111111",
                    DeliveryAddress = "9 Business Avenue, Dhaka, Bangladesh",
                    ItemDescription = "Electronics",
                    Amount = 5400m,
                    CodAmount = 5400m,
                    Status = OrderStatus.InTransit,
                    CreatedAtUtc = now.AddDays(-2),
                    UpdatedAtUtc = now.AddDays(-1)
                },
                new Order
                {
                    OrderId = Guid.NewGuid(),
                    OrderNumber = "ORD-SAMPLE-0003",
                    CustomerId = customer.UserId,
                    MerchantId = merchant.MerchantId,
                    RecipientName = "Cathy Customer",
                    RecipientPhone = "01711111111",
                    DeliveryAddress = "45 Green Road, Dhaka, Bangladesh",
                    ItemDescription = "Groceries",
                    Amount = 800m,
                    CodAmount = 0m,
                    Status = OrderStatus.Pending,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                });

            await db.SaveChangesAsync();
        }

        private static async Task EnsureRolesAsync(ApplicationDbContext db)
        {
            if (await db.Roles.AnyAsync())
                return;

            db.Roles.AddRange(
                new Role { RoleId = (int)RoleType.Admin, Name = nameof(RoleType.Admin), Description = "Full system administration access" },
                new Role { RoleId = (int)RoleType.BranchManager, Name = nameof(RoleType.BranchManager), Description = "Manages a branch and its delivery agents" },
                new Role { RoleId = (int)RoleType.DeliveryAgent, Name = nameof(RoleType.DeliveryAgent), Description = "Delivers shipments to customers" },
                new Role { RoleId = (int)RoleType.Merchant, Name = nameof(RoleType.Merchant), Description = "Business that ships parcels through the courier" },
                new Role { RoleId = (int)RoleType.Customer, Name = nameof(RoleType.Customer), Description = "End customer who receives shipments" });

            await db.SaveChangesAsync();
        }
    }
}
