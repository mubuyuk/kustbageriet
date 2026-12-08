using Kustbageriet.Infrastructure.Data;
using Kustbageriet.Tests.Repositories;
using Kustbageriet.Web.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Kustbageriet.Tests;

public class KustbagerietWebApplicationFactory
    : WebApplicationFactory<Program>
{
    public FakeTimeProvider Clock { get; }

    public KustbagerietWebApplicationFactory(
        DateTimeOffset? initialTime = null)
    {
        Clock = new FakeTimeProvider(
            initialTime ?? new DateTimeOffset(
                2026, 12, 6, 12, 0, 0, TimeSpan.Zero));
    }

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // No database in API tests: drop EF Core and use in-memory repositories.
            services.RemoveAll<KustbagerietDbContext>();
            services.RemoveAll<DbContextOptions<KustbagerietDbContext>>();
            services.RemoveAll<IProductRepository>();
            services.RemoveAll<IOrderRepository>();
            services.RemoveAll<TimeProvider>();

            services.AddSingleton<IProductRepository,
                InMemoryProductRepository>();

            services.AddSingleton<IOrderRepository,
                InMemoryOrderRepository>();

            services.AddSingleton<TimeProvider>(Clock);
        });
    }
}
