using System.Collections.Concurrent;
using Kustbageriet.Core.Models;
using Kustbageriet.Web.Repositories;

namespace Kustbageriet.Tests.Repositories;

public class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<string, Order> _orders = new();

    public Task CreateAsync(Order order)
    {
        if (!_orders.TryAdd(order.Id, order))
            throw new InvalidOperationException("Order already exists.");

        return Task.CompletedTask;
    }
}
