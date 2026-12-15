using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using CustomerOrderApi.Models;

namespace CustomerOrderApi.Data
{
    public class AppDbContext : IdentityDbContext<IdentityUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        public DbSet<Customer> Customers { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Order>()
                .HasOne<Customer>()
                .WithMany()
                .HasForeignKey(o => o.CustomerId);

            modelBuilder.Entity<Customer>().HasData(
                new Customer { Id = 1, Name = "Иван Иванов", Email = "ivan@example.com" },
                new Customer { Id = 2, Name = "Мария Петрова", Email = "maria@example.com" }
            );

            modelBuilder.Entity<Order>().HasData(
                new Order { Id = 1, CustomerId = 1, Product = "Ноутбук", Amount = 50000, CreatedAt = new DateTime(2025, 10, 10) },
                new Order { Id = 2, CustomerId = 2, Product = "Смартфон", Amount = 30000, CreatedAt = new DateTime(2025, 12, 10) }
            );
            modelBuilder.Entity<ChatMessage>(b =>
            {
                b.HasKey(m => m.Id);
                b.Property(m => m.Text).HasMaxLength(4000); // по необходимости
                b.HasIndex(m => new { m.GroupName, m.SentAt });
                b.HasIndex(m => new { m.ToUserId, m.SentAt });
                b.HasIndex(m => new { m.FromUserId, m.SentAt });
            });
        }
    }
}
