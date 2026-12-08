using Kustbageriet.Web.Repositories;

namespace Kustbageriet.Web.Endpoints;

public static class ProductEndpoints
{
    public static void MapProductEndpoints(this WebApplication app)
    {
        app.MapGet("/api/products",
            async (IProductRepository repository) =>
            {
                return Results.Ok(await repository.GetAllAsync());
            });
    }
}
