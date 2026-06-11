using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Order.Api.Persistence;

/// <summary>Design-time factory so `dotnet ef migrations` can build the context.</summary>
public sealed class OrderStateDbContextFactory : IDesignTimeDbContextFactory<OrderStateDbContext>
{
    public OrderStateDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<OrderStateDbContext>()
            .UseNpgsql("Host=localhost;Database=orders;Username=postgres;Password=postgres",
                npg => npg.MigrationsAssembly(typeof(OrderStateDbContextFactory).Assembly.FullName))
            .Options;

        return new OrderStateDbContext(options);
    }
}
