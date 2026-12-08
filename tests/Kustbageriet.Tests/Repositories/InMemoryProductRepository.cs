using Kustbageriet.Core.Models;
using Kustbageriet.Web.Repositories;

namespace Kustbageriet.Tests.Repositories;

public class InMemoryProductRepository : IProductRepository
{
    private readonly List<Product> _products =
    [
        new() { Id = "1", Name = "Surdegsbröd", Price = 55 },
        new() { Id = "2", Name = "Kanelbulle", Price = 25 },
        new() { Id = "3", Name = "Chokladtårta", Price = 249 }
    ];

    public Task<IReadOnlyList<Product>> GetAllAsync()
    {
        return Task.FromResult<IReadOnlyList<Product>>(_products);
    }
}
