using Kustbageriet.Infrastructure.Data;
using Kustbageriet.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Kustbageriet.Functions.Repositories;

public class SqlProductionReportRepository(KustbagerietDbContext db)
    : IProductionReportRepository
{
    // Translates to a single aggregated query:
    // SELECT p.Id, p.Name, SUM(i.Quantity)
    // FROM OrderItems i
    // JOIN Orders o ON i.OrderId = o.Id
    // JOIN Products p ON i.ProductId = p.Id
    // WHERE o.PickupDate = @pickupDate
    // GROUP BY p.Id, p.Name
    // ORDER BY p.Id
    public async Task<IReadOnlyList<ProductionReportLine>> GetProductionLinesAsync(
        DateOnly pickupDate,
        CancellationToken cancellationToken = default)
    {
        return await db.OrderItems
            .AsNoTracking()
            .Join(
                db.Orders,
                item => EF.Property<string>(
                    item, OrderItemConfiguration.OrderIdProperty),
                order => order.Id,
                (item, order) => new { item, order })
            .Where(x => x.order.PickupDate == pickupDate)
            .Join(
                db.Products,
                x => x.item.ProductId,
                product => product.Id,
                (x, product) => new
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    x.item.Quantity
                })
            .GroupBy(x => new { x.ProductId, x.ProductName })
            .OrderBy(group => group.Key.ProductId)
            .Select(group => new ProductionReportLine(
                group.Key.ProductId,
                group.Key.ProductName,
                group.Sum(x => x.Quantity)))
            .ToListAsync(cancellationToken);
    }
}
