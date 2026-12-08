using Kustbageriet.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Kustbageriet.Infrastructure.Data;

public class KustbagerietDbContext(DbContextOptions<KustbagerietDbContext> options)
    : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(KustbagerietDbContext).Assembly);
    }
}
