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
        public const string RiderLogin = "rider";
        public const string RiderPassword = "Rider@12345";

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
            var rider = NewUser("Rana", "Rider", RiderLogin, "rider@courier.local", RiderPassword, RoleType.DeliveryAgent);
            db.Users.AddRange(admin, customer, merchantUser, rider);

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

            var catDocuments = NewCategory("Documents", "Letters, papers and light document parcels.", now);
            var catElectronics = NewCategory("Electronics", "Phones, gadgets and electronic goods.", now);
            var catFragile = NewCategory("Fragile", "Glass, ceramics and breakable items — handle with care.", now);
            var catFood = NewCategory("Food & Perishable", "Food, groceries and time-sensitive perishables.", now);
            var catApparel = NewCategory("Apparel", "Clothing, shoes and accessories.", now);
            db.ParcelCategories.AddRange(catDocuments, catElectronics, catFragile, catFood, catApparel);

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

            var deliveredOrder = new Order
            {
                OrderId = Guid.NewGuid(),
                OrderNumber = "ORD-SAMPLE-0001",
                TrackingNumber = "CMS1000000001",
                CustomerId = customer.UserId,
                MerchantId = null,
                RecipientName = "Cathy Customer",
                RecipientPhone = "01711111111",
                DeliveryAddress = "45 Green Road, Dhaka, Bangladesh",
                ItemDescription = "Books",
                ParcelCategoryId = catDocuments.ParcelCategoryId,
                WeightKg = 1.5m,
                LengthCm = 30m,
                WidthCm = 22m,
                HeightCm = 8m,
                DeliveryInstructions = "Leave with building reception if not home.",
                Amount = 1200m,
                CodAmount = 1200m,
                Status = OrderStatus.Delivered,
                EstimatedDeliveryUtc = TrackingService.EstimateDeliveryUtc(now.AddDays(-6)),
                DeliveredAtUtc = now.AddDays(-4),
                CreatedAtUtc = now.AddDays(-6),
                UpdatedAtUtc = now.AddDays(-4)
            };

            var inTransitOrder = new Order
            {
                OrderId = Guid.NewGuid(),
                OrderNumber = "ORD-SAMPLE-0002",
                TrackingNumber = "CMS1000000002",
                CustomerId = customer.UserId,
                MerchantId = merchant.MerchantId,
                RecipientName = "Cathy Customer",
                RecipientPhone = "01711111111",
                DeliveryAddress = "9 Business Avenue, Dhaka, Bangladesh",
                ItemDescription = "Wireless headphones",
                ParcelCategoryId = catElectronics.ParcelCategoryId,
                WeightKg = 0.4m,
                LengthCm = 20m,
                WidthCm = 18m,
                HeightCm = 9m,
                DeliveryInstructions = "Fragile — do not drop.",
                Amount = 5400m,
                CodAmount = 5400m,
                Status = OrderStatus.InTransit,
                EstimatedDeliveryUtc = TrackingService.EstimateDeliveryUtc(now.AddDays(-2)),
                CreatedAtUtc = now.AddDays(-2),
                UpdatedAtUtc = now.AddDays(-1)
            };

            var pendingOrder = new Order
            {
                OrderId = Guid.NewGuid(),
                OrderNumber = "ORD-SAMPLE-0003",
                TrackingNumber = "CMS1000000003",
                CustomerId = customer.UserId,
                MerchantId = merchant.MerchantId,
                RecipientName = "Cathy Customer",
                RecipientPhone = "01711111111",
                DeliveryAddress = "45 Green Road, Dhaka, Bangladesh",
                ItemDescription = "Groceries",
                ParcelCategoryId = catFood.ParcelCategoryId,
                WeightKg = 3.2m,
                Amount = 800m,
                CodAmount = 0m,
                Status = OrderStatus.Pending,
                EstimatedDeliveryUtc = TrackingService.EstimateDeliveryUtc(now),
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            db.Orders.AddRange(deliveredOrder, inTransitOrder, pendingOrder);

            // Checkpoint histories so the customer tracking timeline has something to show.
            db.TrackingEvents.AddRange(
                // Delivered end-to-end.
                NewEvent(deliveredOrder, OrderStatus.Pending, now.AddDays(-6), "Dhaka"),
                NewEvent(deliveredOrder, OrderStatus.Confirmed, now.AddDays(-6).AddHours(4), "Dhaka Central Hub"),
                NewEvent(deliveredOrder, OrderStatus.PickedUp, now.AddDays(-5), "Dhaka Central Hub"),
                NewEvent(deliveredOrder, OrderStatus.InTransit, now.AddDays(-5).AddHours(9), "Mirpur Sorting Facility, Dhaka",
                    "Departed the sorting facility, out for delivery."),
                NewEvent(deliveredOrder, OrderStatus.Delivered, now.AddDays(-4), "45 Green Road, Dhaka",
                    "Delivered and signed for by the building reception."),

                // Halfway through its journey.
                NewEvent(inTransitOrder, OrderStatus.Pending, now.AddDays(-2), "Dhaka"),
                NewEvent(inTransitOrder, OrderStatus.Confirmed, now.AddDays(-2).AddHours(3), "Acme Supplies, 12 Trade Street, Dhaka"),
                NewEvent(inTransitOrder, OrderStatus.PickedUp, now.AddDays(-1).AddHours(-6), "Acme Supplies, 12 Trade Street, Dhaka"),
                NewEvent(inTransitOrder, OrderStatus.InTransit, now.AddDays(-1), "Tejgaon Sorting Hub, Dhaka",
                    "Arrived at the Tejgaon sorting hub and is being routed for delivery."),

                // Just booked — no hub scan yet.
                NewEvent(pendingOrder, OrderStatus.Pending, now));
            db.Orders.AddRange(
                new Order
                {
                    OrderId = Guid.NewGuid(),
                    OrderNumber = "ORD-SAMPLE-0001",
                    TrackingNumber = "CMS1000000001",
                    CustomerId = customer.UserId,
                    MerchantId = null,
                    RecipientName = "Cathy Customer",
                    RecipientPhone = "01711111111",
                    DeliveryAddress = "45 Green Road, Dhaka, Bangladesh",
                    ItemDescription = "Books",
                    ParcelCategoryId = catDocuments.ParcelCategoryId,
                    WeightKg = 1.5m,
                    LengthCm = 30m,
                    WidthCm = 22m,
                    HeightCm = 8m,
                    DeliveryInstructions = "Leave with building reception if not home.",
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
                    TrackingNumber = "CMS1000000002",
                    CustomerId = customer.UserId,
                    MerchantId = merchant.MerchantId,
                    RecipientName = "Cathy Customer",
                    RecipientPhone = "01711111111",
                    DeliveryAddress = "9 Business Avenue, Dhaka, Bangladesh",
                    ItemDescription = "Wireless headphones",
                    ParcelCategoryId = catElectronics.ParcelCategoryId,
                    WeightKg = 0.4m,
                    LengthCm = 20m,
                    WidthCm = 18m,
                    HeightCm = 9m,
                    DeliveryInstructions = "Fragile — do not drop.",
                    Amount = 5400m,
                    CodAmount = 5400m,
                    Status = OrderStatus.OutForDelivery,
                    AssignedAgentId = rider.UserId,
                    RouteDate = now.Date,
                    RouteSequence = 1,
                    DeliveryOtp = "482913",
                    OtpVerified = false,
                    CreatedAtUtc = now.AddDays(-2),
                    UpdatedAtUtc = now.AddDays(-1)
                },
                new Order
                {
                    OrderId = Guid.NewGuid(),
                    OrderNumber = "ORD-SAMPLE-0003",
                    TrackingNumber = "CMS1000000003",
                    CustomerId = customer.UserId,
                    MerchantId = merchant.MerchantId,
                    RecipientName = "Cathy Customer",
                    RecipientPhone = "01711111111",
                    DeliveryAddress = "45 Green Road, Dhaka, Bangladesh",
                    ItemDescription = "Groceries",
                    ParcelCategoryId = catFood.ParcelCategoryId,
                    WeightKg = 3.2m,
                    Amount = 800m,
                    CodAmount = 0m,
                    Status = OrderStatus.OutForDelivery,
                    AssignedAgentId = rider.UserId,
                    RouteDate = now.Date,
                    RouteSequence = 2,
                    DeliveryOtp = "605218",
                    OtpVerified = false,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                });

            db.Pickups.AddRange(
                new Pickup
                {
                    PickupId = Guid.NewGuid(),
                    PickupNumber = "PU-SAMPLE-0001",
                    MerchantId = merchant.MerchantId,
                    RequestedByUserId = merchantUser.UserId,
                    ContactName = "Mark Merchant",
                    ContactPhone = "0123456789",
                    PickupAddress = "12 Trade Street, Dhaka",
                    ItemCount = 5,
                    Notes = "Boxes ready at the back entrance.",
                    Status = PickupStatus.Requested,
                    CreatedAtUtc = now.AddHours(-5),
                    UpdatedAtUtc = now.AddHours(-5)
                },
                new Pickup
                {
                    PickupId = Guid.NewGuid(),
                    PickupNumber = "PU-SAMPLE-0002",
                    MerchantId = merchant.MerchantId,
                    RequestedByUserId = merchantUser.UserId,
                    ContactName = "Mark Merchant",
                    ContactPhone = "0123456789",
                    PickupAddress = "12 Trade Street, Dhaka",
                    ItemCount = 3,
                    Status = PickupStatus.Assigned,
                    ScheduledDate = now.Date.AddDays(1),
                    TimeSlot = "09:00–12:00",
                    AssignedRiderId = rider.UserId,
                    CreatedAtUtc = now.AddDays(-1),
                    UpdatedAtUtc = now.AddHours(-2)
                },
                new Pickup
                {
                    PickupId = Guid.NewGuid(),
                    PickupNumber = "PU-SAMPLE-0003",
                    MerchantId = merchant.MerchantId,
                    RequestedByUserId = merchantUser.UserId,
                    ContactName = "Mark Merchant",
                    ContactPhone = "0123456789",
                    PickupAddress = "12 Trade Street, Dhaka",
                    ItemCount = 8,
                    Status = PickupStatus.Completed,
                    ScheduledDate = now.Date.AddDays(-2),
                    TimeSlot = "14:00–17:00",
                    AssignedRiderId = rider.UserId,
                    ConfirmedAtUtc = now.AddDays(-2).AddHours(3),
                    ConfirmedByUserId = rider.UserId,
                    ConfirmationNotes = "All 8 parcels collected and scanned.",
                    CreatedAtUtc = now.AddDays(-3),
                    UpdatedAtUtc = now.AddDays(-2).AddHours(3)
                });

            await db.SaveChangesAsync();
        }

        /// <summary>A tracking checkpoint; falls back to the standard wording for the status.</summary>
        private static TrackingEvent NewEvent(Order order, OrderStatus status, DateTime occurredAtUtc,
                                              string? location = null, string? description = null) => new()
        {
            TrackingEventId = Guid.NewGuid(),
            OrderId = order.OrderId,
            Status = status,
            Location = location,
            Description = description ?? TrackingService.DescribeStatus(status),
            OccurredAtUtc = occurredAtUtc
        };

        private static ParcelCategory NewCategory(string name, string description, DateTime now) => new()
        {
            ParcelCategoryId = Guid.NewGuid(),
            Name = name,
            Description = description,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        /// <summary>
        /// Minimal bootstrap for a real (SQL Server) database: makes sure the roles exist
        /// and that there is at least one Admin account to sign in with and assign roles.
        /// Does NOT add sample customers/merchants/orders. Safe to call on every startup.
        /// </summary>
        public static async Task EnsureAdminAsync(ApplicationDbContext db, IPasswordHasher hasher)
        {
            await EnsureRolesAsync(db);
            await EnsureParcelCategoriesAsync(db);

            if (await db.Users.AnyAsync(u => u.RoleId == (int)RoleType.Admin))
                return; // an admin already exists

            hasher.CreateHash(AdminPassword, out var hash, out var salt);
            var now = DateTime.UtcNow;
            db.Users.Add(new User
            {
                UserId = Guid.NewGuid(),
                FirstName = "System",
                LastName = "Administrator",
                Username = AdminLogin,
                Email = "admin@courier.local",
                PhoneNumber = "01700000000",
                PasswordHash = hash,
                PasswordSalt = salt,
                IsActive = true,
                RoleId = (int)RoleType.Admin,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });

            await db.SaveChangesAsync();
        }

        /// <summary>Seeds the default parcel categories if none exist yet.</summary>
        private static async Task EnsureParcelCategoriesAsync(ApplicationDbContext db)
        {
            if (await db.ParcelCategories.AnyAsync())
                return;

            var now = DateTime.UtcNow;
            db.ParcelCategories.AddRange(
                NewCategory("Documents", "Letters, papers and light document parcels.", now),
                NewCategory("Electronics", "Phones, gadgets and electronic goods.", now),
                NewCategory("Fragile", "Glass, ceramics and breakable items — handle with care.", now),
                NewCategory("Food & Perishable", "Food, groceries and time-sensitive perishables.", now),
                NewCategory("Apparel", "Clothing, shoes and accessories.", now));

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
