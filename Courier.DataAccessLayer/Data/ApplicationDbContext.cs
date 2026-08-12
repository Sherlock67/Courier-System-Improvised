using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

namespace Courier.DataAccessLayer.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {

        }

        public DbSet<User> Users { get; set; } = default!;
        public DbSet<Role> Roles { get; set; } = default!;
        public DbSet<RefreshToken> RefreshTokens { get; set; } = default!;
        public DbSet<PasswordResetToken> PasswordResetTokens { get; set; } = default!;
        public DbSet<ActivityLog> ActivityLogs { get; set; } = default!;
        public DbSet<Merchant> Merchants { get; set; } = default!;
        public DbSet<CustomerAddress> CustomerAddresses { get; set; } = default!;
        public DbSet<Order> Orders { get; set; } = default!;
        public DbSet<ParcelCategory> ParcelCategories { get; set; } = default!;
        public DbSet<ParcelDocument> ParcelDocuments { get; set; } = default!;
        public DbSet<Pickup> Pickups { get; set; } = default!;
        public DbSet<DeliveryAttempt> DeliveryAttempts { get; set; } = default!;
        public DbSet<ParcelReturn> ParcelReturns { get; set; } = default!;
        public DbSet<TrackingEvent> TrackingEvents { get; set; } = default!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasIndex(u => u.Username).IsUnique();
                entity.HasIndex(u => u.Email).IsUnique();

                entity.HasOne(u => u.Role)
                      .WithMany(r => r.Users)
                      .HasForeignKey(u => u.RoleId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Role>(entity =>
            {
                entity.HasIndex(r => r.Name).IsUnique();
            });

            modelBuilder.Entity<RefreshToken>(entity =>
            {
                entity.HasIndex(rt => rt.TokenHash);
                entity.HasOne(rt => rt.User)
                      .WithMany(u => u.RefreshTokens)
                      .HasForeignKey(rt => rt.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<PasswordResetToken>(entity =>
            {
                entity.HasIndex(pr => pr.TokenHash);
                entity.HasOne(pr => pr.User)
                      .WithMany(u => u.PasswordResetTokens)
                      .HasForeignKey(pr => pr.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ActivityLog>(entity =>
            {
                entity.HasIndex(a => a.CreatedAtUtc);
                entity.HasOne(a => a.User)
                      .WithMany()
                      .HasForeignKey(a => a.UserId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Merchant>(entity =>
            {
                entity.HasIndex(m => m.UserId).IsUnique();
                entity.HasIndex(m => m.BusinessName);
                entity.HasOne(m => m.User)
                      .WithOne()
                      .HasForeignKey<Merchant>(m => m.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<CustomerAddress>(entity =>
            {
                entity.HasIndex(a => a.UserId);
                entity.HasOne(a => a.User)
                      .WithMany()
                      .HasForeignKey(a => a.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Order>(entity =>
            {
                entity.HasIndex(o => o.OrderNumber).IsUnique();
                entity.HasIndex(o => o.TrackingNumber).IsUnique();
                entity.HasIndex(o => o.CustomerId);
                entity.HasIndex(o => o.MerchantId);
                entity.Property(o => o.Amount).HasPrecision(18, 2);
                entity.Property(o => o.CodAmount).HasPrecision(18, 2);
                entity.Property(o => o.WeightKg).HasPrecision(10, 3);
                entity.Property(o => o.LengthCm).HasPrecision(10, 2);
                entity.Property(o => o.WidthCm).HasPrecision(10, 2);
                entity.Property(o => o.HeightCm).HasPrecision(10, 2);

                // Restrict (not Cascade): a second cascade path into Orders already
                // exists via Merchant, and SQL Server forbids multiple cascade paths.
                entity.HasOne(o => o.Customer)
                      .WithMany()
                      .HasForeignKey(o => o.CustomerId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Merchant is optional; avoid a second cascade path into Orders.
                entity.HasOne(o => o.Merchant)
                      .WithMany(m => m.Orders)
                      .HasForeignKey(o => o.MerchantId)
                      .OnDelete(DeleteBehavior.SetNull);

                // Category is optional; keep parcels when a category is removed.
                entity.HasOne(o => o.ParcelCategory)
                      .WithMany(c => c.Orders)
                      .HasForeignKey(o => o.ParcelCategoryId)
                      .OnDelete(DeleteBehavior.SetNull);

                // Restrict (not SetNull): Users already reaches Orders via
                // Merchant, and SQL Server forbids multiple cascade paths.
                // Unassign the agent in the service before deleting the account.
                entity.HasOne(o => o.AssignedAgent)
                      .WithMany()
                      .HasForeignKey(o => o.AssignedAgentId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Pickup is optional; detach the parcel rather than delete it.
                entity.HasOne(o => o.Pickup)
                      .WithMany()
                      .HasForeignKey(o => o.PickupId)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(o => o.AssignedAgentId);
                entity.HasIndex(o => o.RouteDate);
                entity.HasIndex(o => o.PickupId);
            });

            modelBuilder.Entity<ParcelCategory>(entity =>
            {
                entity.HasIndex(c => c.Name).IsUnique();
            });

            modelBuilder.Entity<ParcelDocument>(entity =>
            {
                entity.HasIndex(d => d.OrderId);
                entity.HasOne(d => d.Order)
                      .WithMany(o => o.Documents)
                      .HasForeignKey(d => d.OrderId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<DeliveryAttempt>(entity =>
            {
                entity.HasIndex(d => d.OrderId);

                entity.HasOne(d => d.Order)
                      .WithMany(o => o.DeliveryAttempts)
                      .HasForeignKey(d => d.OrderId)
                      .OnDelete(DeleteBehavior.Cascade);

                // Agent is optional; keep the attempt record if the agent is removed.
                entity.HasOne(d => d.Agent)
                      .WithMany()
                      .HasForeignKey(d => d.AgentId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<ParcelReturn>(entity =>
            {
                entity.HasIndex(r => r.ReturnNumber).IsUnique();
                entity.HasIndex(r => r.OrderId);
                entity.HasIndex(r => r.Status);

                entity.HasOne(r => r.Order)
                      .WithMany(o => o.Returns)
                      .HasForeignKey(r => r.OrderId)
                      .OnDelete(DeleteBehavior.Cascade);

                // Keep the requester link (Restrict) — avoids a second cascade path.
                entity.HasOne(r => r.RequestedByUser)
                      .WithMany()
                      .HasForeignKey(r => r.RequestedByUserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(r => r.AssignedAgent)
                      .WithMany()
                      .HasForeignKey(r => r.AssignedAgentId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Pickup>(entity =>
            {
                entity.HasIndex(p => p.PickupNumber).IsUnique();
                entity.HasIndex(p => p.MerchantId);
                entity.HasIndex(p => p.AssignedRiderId);
                entity.HasIndex(p => p.Status);

                // Merchant is optional; detach the pickup rather than delete it.
                entity.HasOne(p => p.Merchant)
                      .WithMany()
                      .HasForeignKey(p => p.MerchantId)
                      .OnDelete(DeleteBehavior.SetNull);

                // Requester must remain (Restrict) — avoids a cascade path into Pickups.
                entity.HasOne(p => p.RequestedByUser)
                      .WithMany()
                      .HasForeignKey(p => p.RequestedByUserId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Restrict (not SetNull): Users already reaches Pickups via
                // Merchant, and SQL Server forbids multiple cascade paths.
                // Unassign the rider in the service before deleting the account.
                entity.HasOne(p => p.AssignedRider)
                      .WithMany()
                      .HasForeignKey(p => p.AssignedRiderId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<TrackingEvent>(entity =>
            {
                // The timeline is always read per parcel, oldest checkpoint first.
                entity.HasIndex(e => new { e.OrderId, e.OccurredAtUtc });
                entity.HasOne(e => e.Order)
                      .WithMany(o => o.TrackingEvents)
                      .HasForeignKey(e => e.OrderId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Seed the canonical roles. Values mirror the RoleType enum.
            modelBuilder.Entity<Role>().HasData(
                new Role { RoleId = (int)RoleType.Admin, Name = nameof(RoleType.Admin), Description = "Full system administration access" },
                new Role { RoleId = (int)RoleType.BranchManager, Name = nameof(RoleType.BranchManager), Description = "Manages a branch and its delivery agents" },
                new Role { RoleId = (int)RoleType.DeliveryAgent, Name = nameof(RoleType.DeliveryAgent), Description = "Delivers shipments to customers" },
                new Role { RoleId = (int)RoleType.Merchant, Name = nameof(RoleType.Merchant), Description = "Business that ships parcels through the courier" },
                new Role { RoleId = (int)RoleType.Customer, Name = nameof(RoleType.Customer), Description = "End customer who receives shipments" }
            );
        }
    }
}
