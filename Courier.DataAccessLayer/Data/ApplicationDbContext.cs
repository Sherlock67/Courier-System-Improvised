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
                entity.HasIndex(o => o.CustomerId);
                entity.HasIndex(o => o.MerchantId);
                entity.Property(o => o.Amount).HasPrecision(18, 2);
                entity.Property(o => o.CodAmount).HasPrecision(18, 2);

                entity.HasOne(o => o.Customer)
                      .WithMany()
                      .HasForeignKey(o => o.CustomerId)
                      .OnDelete(DeleteBehavior.Cascade);

                // Merchant is optional; avoid a second cascade path into Orders.
                entity.HasOne(o => o.Merchant)
                      .WithMany(m => m.Orders)
                      .HasForeignKey(o => o.MerchantId)
                      .OnDelete(DeleteBehavior.SetNull);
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
