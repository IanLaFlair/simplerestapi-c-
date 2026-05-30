using Microsoft.EntityFrameworkCore;
using RestApi.Models;

namespace RestApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var product = modelBuilder.Entity<Product>();

        product.ToTable("products");
        product.HasKey(p => p.Id);

        product.Property(p => p.Id).HasColumnName("id").ValueGeneratedOnAdd();
        product.Property(p => p.Name).HasColumnName("name").IsRequired().HasMaxLength(200);
        product.Property(p => p.Price).HasColumnName("price").HasColumnType("numeric(12,2)");
        product.Property(p => p.Stock).HasColumnName("stock");
        product.Property(p => p.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone");

        // Seed data — reproducible initial catalog.
        // Static CreatedAt so the migration is deterministic (no DateTime.Now in seeds).
        var seedDate = new DateTime(2026, 5, 30, 0, 0, 0, DateTimeKind.Utc);
        product.HasData(
            new Product { Id = 1, Name = "Mechanical Keyboard", Price = 750_000m, Stock = 25, CreatedAt = seedDate },
            new Product { Id = 2, Name = "Wireless Mouse", Price = 250_000m, Stock = 40, CreatedAt = seedDate },
            new Product { Id = 3, Name = "27\" 4K Monitor", Price = 3_500_000m, Stock = 10, CreatedAt = seedDate }
        );
    }
}
