using LaundryServiceAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace LaundryServiceAPI.Data
{
	public class AppDbContext : DbContext
	{
		public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

		// Danh sách các bảng trong Database
		public DbSet<User> Users { get; set; }
		public DbSet<ServiceItem> ServiceItems { get; set; }
		public DbSet<Order> Orders { get; set; }
		public DbSet<StoredFile> StoredFiles { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<User>().Property(user => user.Role)
                .HasDefaultValue(UserRoles.Customer);
            modelBuilder.Entity<User>().HasIndex(user => user.Username).IsUnique();
            modelBuilder.Entity<User>().Property(user => user.CreatedAt)
                .HasDefaultValueSql("SYSUTCDATETIME()")
                .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        }
		
	}
}
