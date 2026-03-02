using DotWatch.Sample.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace DotWatch.Sample.WebApi.Data;

public sealed class SampleDbContext : DbContext
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();

    public SampleDbContext(DbContextOptions<SampleDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Electronics" },
            new Category { Id = 2, Name = "Books" },
            new Category { Id = 3, Name = "Clothing" }
        );

        modelBuilder.Entity<Product>().HasData(
            new Product { Id = 1, Name = "Laptop", Price = 999.99m, CategoryId = 1 },
            new Product { Id = 2, Name = "Mouse", Price = 29.99m, CategoryId = 1 },
            new Product { Id = 3, Name = "C# in Depth", Price = 49.99m, CategoryId = 2 },
            new Product { Id = 4, Name = "T-Shirt", Price = 19.99m, CategoryId = 3 }
        );
    }
}
