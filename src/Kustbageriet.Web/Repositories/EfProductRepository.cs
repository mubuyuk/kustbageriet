using Kustbageriet.Core.Models;
using Kustbageriet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Kustbageriet.Web.Repositories;

public class EfProductRepository(KustbagerietDbContext db) : IProductRepository
{
    public async Task<IReadOnlyList<Product>> GetAllAsync()
    {
        return await db.Products
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .ToListAsync();
    }
}
