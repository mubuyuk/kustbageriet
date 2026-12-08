using Kustbageriet.Core.Models;

namespace Kustbageriet.Web.Repositories;

public interface IOrderRepository
{
    Task CreateAsync(Order order);
}
