using Kustbageriet.Core.Models;

namespace Kustbageriet.Web.Repositories;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync();
}
