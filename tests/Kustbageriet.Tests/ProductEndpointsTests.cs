using System.Net;
using System.Net.Http.Json;
using Kustbageriet.Core.Models;

namespace Kustbageriet.Tests;

public class ProductEndpointsTests
{
    [Fact]
    public async Task GetProducts_ReturnsThreeProducts()
    {
        // Arrange
        using var factory =
            new KustbagerietWebApplicationFactory();

        using var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/products");

        var products = await response.Content
            .ReadFromJsonAsync<List<Product>>();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(products);
        Assert.Equal(3, products.Count);
    }
}