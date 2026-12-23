using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Infrastructure.Data;
using Ecommerce.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.IntegrationTests.Controllers;

public class CartBoundaryTests
{
    [Theory]
    [InlineData("increase", int.MaxValue)]
    [InlineData("increase", 0)]
    [InlineData("increase", -1)]
    [InlineData("decrease", 0)]
    [InlineData("decrease", -1)]
    public async Task InvalidQuantityChanges_DoNotCorruptCart(string operation, int delta)
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Guest-Cart-Id", Guid.NewGuid().ToString());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var product = await db.Products.Include(p => p.Variants).FirstAsync(p => p.Variants.Any(v => v.Quantity > 2));
        var variant = product.Variants.First(v => v.Quantity > 2);
        var add = await client.PostAsJsonAsync("/api/v1/Cart/add", new { productId = product.Id, productVariantId = variant.Id, quantity = 1 });
        add.StatusCode.Should().Be(HttpStatusCode.OK);
        var cart = await add.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = cart.GetProperty("items")[0].GetProperty("cartItemId").GetGuid();
        var changed = await client.PutAsync($"/api/v1/Cart/{operation}/{itemId}?delta={delta}", null);
        changed.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var after = await client.GetFromJsonAsync<JsonElement>("/api/v1/Cart");
        after.GetProperty("items")[0].GetProperty("quantity").GetInt32().Should().Be(1);
        after.GetProperty("finalAmount").GetDecimal().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task AnotherGuest_CannotChangeOrRemoveCartItems()
    {
        using var factory = new CustomWebAppFactory();
        using var owner = factory.CreateClient();
        using var other = factory.CreateClient();
        owner.DefaultRequestHeaders.Add("X-Guest-Cart-Id", Guid.NewGuid().ToString());
        other.DefaultRequestHeaders.Add("X-Guest-Cart-Id", Guid.NewGuid().ToString());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var product = await db.Products.Include(p => p.Variants).FirstAsync(p => p.Variants.Any(v => v.Quantity > 2));
        var variant = product.Variants.First(v => v.Quantity > 2);
        var added = await owner.PostAsJsonAsync("/api/v1/Cart/add", new { productId = product.Id, productVariantId = variant.Id, quantity = 1 });
        var cart = await added.Content.ReadFromJsonAsync<JsonElement>();
        var id = cart.GetProperty("items")[0].GetProperty("cartItemId").GetGuid();
        (await other.PutAsync($"/api/v1/Cart/increase/{id}", null)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await other.DeleteAsync($"/api/v1/Cart/{id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var unchanged = await owner.GetFromJsonAsync<JsonElement>("/api/v1/Cart");
        unchanged.GetProperty("items")[0].GetProperty("quantity").GetInt32().Should().Be(1);
    }
}
