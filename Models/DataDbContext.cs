using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Restaurant.Models
{
    public class DataDbContext : IdentityDbContext<ApplicationUser>
    {
        public DataDbContext(DbContextOptions<DataDbContext> options) : base(options) { }

        public DbSet<Category> Categories => Set<Category>();
        public DbSet<MenuItem> MenuItems => Set<MenuItem>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<Reservation> Reservations => Set<Reservation>();
        public DbSet<Offer> Offers => Set<Offer>();
        public DbSet<Testimonial> Testimonials => Set<Testimonial>();
        public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<DeliveryRider> DeliveryRiders => Set<DeliveryRider>();
        public DbSet<Payment> Payments => Set<Payment>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Category>(e =>
            {
                e.HasIndex(c => c.Name).IsUnique();
            });

            builder.Entity<MenuItem>(e =>
            {
                e.HasOne(m => m.Category)
                 .WithMany(c => c.MenuItems)
                 .HasForeignKey(m => m.CategoryId)
                 .OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(m => m.IsAvailable);
            });

            builder.Entity<Order>(e =>
            {
                e.HasIndex(o => o.OrderNumber).IsUnique();
                e.HasIndex(o => o.CreatedAt);
                e.HasIndex(o => o.Status);
                e.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
                e.Property(o => o.PaymentMethod).HasConversion<string>().HasMaxLength(30);
                e.Property(o => o.PaymentStatus).HasConversion<string>().HasMaxLength(20);
                e.HasOne(o => o.Customer).WithMany(c => c.Orders)
                 .HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.SetNull);
                e.HasOne(o => o.Rider).WithMany(r => r.Orders)
                 .HasForeignKey(o => o.RiderId).OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<Customer>(e =>
            {
                e.HasIndex(c => c.Phone).IsUnique();
            });

            builder.Entity<DeliveryRider>(e =>
            {
                e.HasIndex(r => r.Phone).IsUnique();
                e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
                e.Property(r => r.Vehicle).HasConversion<string>().HasMaxLength(20);
            });

            builder.Entity<Payment>(e =>
            {
                e.HasOne(p => p.Order).WithMany(o => o.Payments)
                 .HasForeignKey(p => p.OrderId).OnDelete(DeleteBehavior.Cascade);
                e.Property(p => p.Method).HasConversion<string>().HasMaxLength(30);
                e.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
                e.HasIndex(p => p.PaidAt);
            });

            builder.Entity<OrderItem>(e =>
            {
                e.HasOne(i => i.Order)
                 .WithMany(o => o.Items)
                 .HasForeignKey(i => i.OrderId)
                 .OnDelete(DeleteBehavior.Cascade);
                e.HasOne(i => i.MenuItem)
                 .WithMany(m => m.OrderItems)
                 .HasForeignKey(i => i.MenuItemId)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<Reservation>(e =>
            {
                e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
                e.HasIndex(r => r.ReservationDate);
            });
        }
    }
}
