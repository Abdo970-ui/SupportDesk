using Microsoft.EntityFrameworkCore;

namespace SupportDesk;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<RefundRequest> Refunds => Set<RefundRequest>();
    public DbSet<User> Users => Set<User>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>().HasData(
            new Order { Id = 101, CustomerId = 1, Status = "Shipped, arrives in 2 days" },
            new Order { Id = 102, CustomerId = 1, Status = "Processing" },
            new Order { Id = 103, CustomerId = 2, Status = "Delivered" });
    }
}