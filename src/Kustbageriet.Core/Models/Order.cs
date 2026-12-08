namespace Kustbageriet.Core.Models;

public class Order
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public DateOnly PickupDate { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public List<OrderItem> Items { get; set; } = [];
}
