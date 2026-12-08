using System.Net;
using System.Net.Http.Json;
using Kustbageriet.Core.Models;

namespace Kustbageriet.Tests;

public class OrderEndpointsTests
{
    [Fact]
    public async Task CreateOrder_ValidItems_ReturnsCreated()
    {
        // Arrange
        using var factory =
            new KustbagerietWebApplicationFactory();

        using var client = factory.CreateClient();

        var items = new List<OrderItem>
        {
            new() { ProductId = "1", Quantity = 2 },
            new() { ProductId = "2", Quantity = 4 }
        };

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/orders", items);

        // Assert
        Assert.Equal(HttpStatusCode.Created,
            response.StatusCode);

        var order = await response.Content
            .ReadFromJsonAsync<Order>();

        Assert.NotNull(order);
        Assert.False(string.IsNullOrWhiteSpace(order.Id));
        Assert.Equal(2, order.Items.Count);

        Assert.Equal("1", order.Items[0].ProductId);
        Assert.Equal(2, order.Items[0].Quantity);

        Assert.Equal("2", order.Items[1].ProductId);
        Assert.Equal(4, order.Items[1].Quantity);

        Assert.Equal(
            new DateOnly(2026, 12, 7),
            order.PickupDate);

        Assert.Equal(
            factory.Clock.GetUtcNow(),
            order.CreatedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreateOrder_InvalidQuantity_ReturnsBadRequest(
        int quantity)
    {
        using var factory =
            new KustbagerietWebApplicationFactory();

        using var client = factory.CreateClient();

        var items = new List<OrderItem>
        {
            new() { ProductId = "1", Quantity = quantity }
        };

        var response = await client.PostAsJsonAsync(
            "/api/orders", items);

        Assert.Equal(HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "Invalid order items.",
            await response.Content.ReadFromJsonAsync<string>());
    }

    [Fact]
    public async Task CreateOrder_UnknownProduct_ReturnsBadRequest()
    {
        using var factory =
            new KustbagerietWebApplicationFactory();

        using var client = factory.CreateClient();

        var items = new List<OrderItem>
        {
            new() { ProductId = "999", Quantity = 2 }
        };

        var response = await client.PostAsJsonAsync(
            "/api/orders", items);

        Assert.Equal(HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "Unknown product.",
            await response.Content.ReadFromJsonAsync<string>());
    }

    [Fact]
    public async Task CreateOrder_EmptyItems_ReturnsBadRequest()
    {
        using var factory =
            new KustbagerietWebApplicationFactory();

        using var client = factory.CreateClient();

        var items = new List<OrderItem>();

        var response = await client.PostAsJsonAsync(
            "/api/orders", items);

        Assert.Equal(HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "Invalid order items.",
            await response.Content.ReadFromJsonAsync<string>());
    }

    [Fact]
    public async Task CreateOrder_NullItem_ReturnsBadRequest()
    {
        using var factory =
            new KustbagerietWebApplicationFactory();

        using var client = factory.CreateClient();

        var items = new List<OrderItem?> { null };

        var response = await client.PostAsJsonAsync(
            "/api/orders", items);

        Assert.Equal(HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Equal(
            "Invalid order items.",
            await response.Content.ReadFromJsonAsync<string>());
    }

    [Theory]
    [InlineData(2026, 12, 6, 22, 59, 2026, 12, 7)]
    [InlineData(2026, 12, 6, 23, 0, 2026, 12, 8)]
    [InlineData(2026, 12, 31, 22, 59, 2027, 1, 1)]
    [InlineData(2026, 12, 31, 23, 0, 2027, 1, 2)]
    [InlineData(2026, 7, 15, 21, 59, 2026, 7, 16)]
    [InlineData(2026, 7, 15, 22, 0, 2026, 7, 17)]
    public async Task CreateOrder_UsesSwedishPickupDate(
    int year,
    int month,
    int day,
    int hour,
    int minute,
    int expectedYear,
    int expectedMonth,
    int expectedDay)
    {
        // Arrange
        var simulatedTime = new DateTimeOffset(
            year, month, day, hour, minute, 0,
            TimeSpan.Zero);

        using var factory =
            new KustbagerietWebApplicationFactory(simulatedTime);

        using var client = factory.CreateClient();

        var items = new List<OrderItem>
        {
            new() { ProductId = "1", Quantity = 1 }
        };

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/orders", items);

        // Assert
        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var order = await response.Content
            .ReadFromJsonAsync<Order>();

        Assert.NotNull(order);

        Assert.Equal(
            new DateOnly(
                expectedYear,
                expectedMonth,
                expectedDay),
            order.PickupDate);

        Assert.Equal(simulatedTime, order.CreatedAt);
    }
}