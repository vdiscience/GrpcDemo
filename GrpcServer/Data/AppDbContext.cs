using Microsoft.EntityFrameworkCore;
using GrpcServer.Models;

namespace GrpcServer.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Id).HasMaxLength(64);
            entity.Property(c => c.FirstName).HasMaxLength(128);
            entity.Property(c => c.LastName).HasMaxLength(128);
            entity.Property(c => c.Email).HasMaxLength(256);
            entity.Property(c => c.Phone).HasMaxLength(64);

            entity.OwnsOne(c => c.Address, addr =>
            {
                addr.Property(a => a.Street).HasMaxLength(256);
                addr.Property(a => a.City).HasMaxLength(128);
                addr.Property(a => a.State).HasMaxLength(64);
                addr.Property(a => a.PostalCode).HasMaxLength(32);
                addr.Property(a => a.Country).HasMaxLength(64);
            });
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Id).HasMaxLength(64);
            entity.Property(o => o.CustomerId).HasMaxLength(64);
            entity.HasIndex(o => o.CustomerId);
            entity.Property(o => o.Notes).HasMaxLength(1024);
            
            entity.HasMany(o => o.Items)
                .WithOne()
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Id).HasMaxLength(64);
            entity.Property(i => i.OrderId).HasMaxLength(64);
            entity.Property(i => i.ProductId).HasMaxLength(64);
            entity.Property(i => i.ProductName).HasMaxLength(256);
            entity.HasIndex(i => i.OrderId);
        });
    }
}
