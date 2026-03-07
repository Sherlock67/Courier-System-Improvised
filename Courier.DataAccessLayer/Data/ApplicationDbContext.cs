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
    }
}
