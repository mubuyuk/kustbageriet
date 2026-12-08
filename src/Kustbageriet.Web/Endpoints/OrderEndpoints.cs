using Kustbageriet.Core.Models;
using Kustbageriet.Web.Repositories;

namespace Kustbageriet.Web.Endpoints;

public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this WebApplication app)
    {
        app.MapPost("/api/orders", async (
            List<OrderItem> items,
            IProductRepository products,
            IOrderRepository orders,
            TimeProvider timeProvider) =>
        {
            if (items.Count == 0 ||
                items.Any(i => i is null || i.Quantity <= 0))
            {
                return Results.BadRequest("Invalid order items.");
            }

            var availableProducts = await products.GetAllAsync();

            if (items.Any(i => !availableProducts.Any(
                p => p.Id == i.ProductId)))
            {
                return Results.BadRequest("Unknown product.");
            }

            var now = timeProvider.GetUtcNow();

            var sweden = TimeZoneInfo.FindSystemTimeZoneById(
                "Europe/Stockholm");

            var today = TimeZoneInfo.ConvertTime(now, sweden);

            var order = new Order
            {
                PickupDate = DateOnly.FromDateTime(today.DateTime)
                    .AddDays(1),
                CreatedAt = now,
                Items = items
            };

            await orders.CreateAsync(order);

            return Results.Json(
                order,
                statusCode: StatusCodes.Status201Created);
        });
    }
}
