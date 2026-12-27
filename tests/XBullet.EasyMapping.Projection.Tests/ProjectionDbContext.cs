using Microsoft.EntityFrameworkCore;

namespace XBullet.EasyMapping.Projection.Tests;

internal sealed class ProjectionDbContext(DbContextOptions<ProjectionDbContext> options) : DbContext(options)
{
    public DbSet<ProjectionOrder> Orders => Set<ProjectionOrder>();

    public bool HideCustomers
    {
        get; set;
    }

    public bool HideProducts
    {
        get; set;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProjectionOrder>().HasMany(order => order.Items)
            .WithOne(item => item.Order).HasForeignKey(item => item.OrderId);
        modelBuilder.Entity<ProjectionCustomer>().HasQueryFilter(customer => !HideCustomers || customer.Name != "Ada");
        modelBuilder.Entity<ProjectionProduct>().HasQueryFilter(product => !HideProducts || product.Name != "Mouse");
    }
}
