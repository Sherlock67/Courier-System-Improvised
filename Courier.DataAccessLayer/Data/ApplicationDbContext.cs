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
