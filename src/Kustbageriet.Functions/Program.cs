using Kustbageriet.Functions.Repositories;
using Kustbageriet.Infrastructure.Data;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

builder.Services.AddDbContext<KustbagerietDbContext>((sp, options) =>
{
    var connectionString = sp.GetRequiredService<IConfiguration>()
        .GetConnectionString("Kustbageriet")
        ?? throw new InvalidOperationException(
            "Connection string 'Kustbageriet' is not configured.");

    options.UseSqlServer(connectionString);
});

builder.Services.AddScoped<IProductionReportRepository,
    SqlProductionReportRepository>();

builder.Build().Run();
