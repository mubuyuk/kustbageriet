using Kustbageriet.Core.Models;
using Kustbageriet.Infrastructure.Data;

namespace Kustbageriet.Web.Repositories;

public class EfOrderRepository(KustbagerietDbContext db) : IOrderRepository
{
    public async Task CreateAsync(Order order)
    {
        db.Orders.Add(order);
        await db.SaveChangesAsync();
    }
}
