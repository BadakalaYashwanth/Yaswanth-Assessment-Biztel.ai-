using Microsoft.EntityFrameworkCore;
using OrderProcessor.Service.Domain;

namespace OrderProcessor.Service.Data;

public class OrderContext : DbContext
{
    public DbSet<Order> Orders { get; set; }
    public DbSet<InvalidOrder> InvalidOrders { get; set; }

    public string DbPath { get; }

    public OrderContext(DbContextOptions<OrderContext> options) : base(options)
    {
        // For development/simplicity, using a local file
        var folder = Environment.SpecialFolder.LocalApplicationData;
        var path = Environment.GetFolderPath(folder);
        DbPath = System.IO.Path.Join(path, "orders.db");
    }

    // Default constructor for design-time only if needed, but passing options is better
    public OrderContext()
    {
         var folder = Environment.SpecialFolder.LocalApplicationData;
         var path = Environment.GetFolderPath(folder);
         DbPath = System.IO.Path.Join(path, "orders.db");
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        if (!options.IsConfigured)
        {
            options.UseSqlite($"Data Source={DbPath}");
        }
    }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>()
            .HasIndex(o => o.OrderId)
            .IsUnique(); // Idempotency check support
    }
}
