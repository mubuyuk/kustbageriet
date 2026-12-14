using Kustbageriet.Infrastructure.Data;
using Kustbageriet.Web.Endpoints;
using Kustbageriet.Web.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// The connection string is resolved lazily so the app (and the API tests,
// which replace the repositories) can start without a database configured.
builder.Services.AddDbContext<KustbagerietDbContext>((sp, options) =>
{
    var connectionString = sp.GetRequiredService<IConfiguration>()
        .GetConnectionString("Kustbageriet")
        ?? throw new InvalidOperationException(
            "Connection string 'Kustbageriet' is not configured.");

    options.UseSqlServer(connectionString);
});

builder.Services.AddScoped<IProductRepository, EfProductRepository>();
builder.Services.AddScoped<IOrderRepository, EfOrderRepository>();

builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

// Serves wwwroot/index.html at "/" together with other static files.
app.UseFileServer();

app.MapProductEndpoints();
app.MapOrderEndpoints();

app.Run();

public partial class Program { }
