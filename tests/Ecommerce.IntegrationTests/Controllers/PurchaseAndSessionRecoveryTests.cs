using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Domain.Entities;
using Ecommerce.Infrastructure.Data;
using Ecommerce.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.IntegrationTests.Controllers;

public class PurchaseAndSessionRecoveryTests
{
    private static HttpClient Client(CustomWebAppFactory factory) => factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false, BaseAddress = new Uri("https://localhost") });

    private static async Task<Guid> Login(CustomWebAppFactory factory, HttpClient client)
    {
        var email = $"recovery-{Guid.NewGuid():N}@example.invalid";
        (await client.PostAsJsonAsync("/api/v1/Auth/register", new { name = "Recovery Test", email, password = "Isolated123!" })).StatusCode.Should().Be(HttpStatusCode.OK);
        await factory.VerifyEmailAsync(email);
        var login = await client.PostAsJsonAsync("/api/v1/Auth/login", new { email, password = "Isolated123!" });
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = await login.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GetProperty("accessToken").GetString());
        client.DefaultRequestHeaders.Add("Cookie", login.Headers.GetValues("Set-Cookie").Single(v => v.StartsWith("urbaniq.refresh=")).Split(';')[0]);
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Users.Where(u => u.Email == email).Select(u => u.UserId).SingleAsync();
    }

    [Fact]
    public async Task RetryingSamePurchase_DoesNotDuplicateOrderOrDeductStockAgain()
    {
        using var factory = new CustomWebAppFactory();
        using var client = Client(factory);
        var userId = await Login(factory, client);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var product = await db.Products.Include(p => p.Variants).FirstAsync(p => p.Variants.Any(v => v.Quantity > 3));
        var variant = product.Variants.First(v => v.Quantity > 3);
        var initialStock = variant.Quantity;
        var address = new Address { AddressId = Guid.NewGuid(), UserId = userId, FullName = "Recovery Test", PhoneNumber = "900000002", Department = "Lima", Province = "Lima", District = "Miraflores", DeliveryZone = "LimaMetropolitana", HouseName = "Test 123", Place = "Lima", Reference = "Test", LandMark = "Test" };
        db.Addresses.Add(address);
        await db.SaveChangesAsync();
        async Task Add() => (await client.PostAsJsonAsync("/api/v1/Cart/add", new { productId = product.Id, productVariantId = variant.Id, quantity = 1 })).StatusCode.Should().Be(HttpStatusCode.OK);
        await Add();
        var transactionId = Guid.NewGuid().ToString();
        var request = new { addressId = address.AddressId, transactionId, paymentMethod = "cod" };
        var placed = await client.PostAsJsonAsync("/api/v1/Order/place-order", request);
        placed.StatusCode.Should().Be(HttpStatusCode.OK, await placed.Content.ReadAsStringAsync());
        var orderId = (await placed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("orderId").GetGuid();
        await Add(); // Items added for a future purchase must survive retrying the previous purchase.
        var retried = await client.PostAsJsonAsync("/api/v1/Order/place-order", request);
        retried.StatusCode.Should().Be(HttpStatusCode.OK);
        (await retried.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("orderId").GetGuid().Should().Be(orderId);
        (await db.Orders.CountAsync(o => o.TransactionId == transactionId)).Should().Be(1);
        await db.Entry(variant).ReloadAsync();
        variant.Quantity.Should().Be(initialStock - 1);
        var cart = await client.GetFromJsonAsync<JsonElement>("/api/v1/Cart");
        cart.GetProperty("items")[0].GetProperty("quantity").GetInt32().Should().Be(1);
    }

    [Theory]
    [InlineData("/api/v1/Auth/refresh-token")]
    [InlineData("/api/v1/Auth/revoke-token")]
    public async Task UntrustedOrigin_CannotRefreshOrRevokeSession(string path)
    {
        using var factory = new CustomWebAppFactory();
        using var client = Client(factory);
        var userId = await Login(factory, client);
        client.DefaultRequestHeaders.Add("Origin", "https://untrusted.example.invalid");
        (await client.PostAsJsonAsync(path, new { })).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var token = await db.RefreshTokens.SingleAsync(t => t.UserId == userId);
        token.IsRevoked.Should().BeFalse();
        (await client.GetAsync("/api/v1/Auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ReplayingOldRefreshCookie_RevokesItsReplacement()
    {
        using var factory = new CustomWebAppFactory();
        using var client = Client(factory);
        var userId = await Login(factory, client);
        client.DefaultRequestHeaders.Add("Origin", "https://localhost");
        var refreshed = await client.PostAsJsonAsync("/api/v1/Auth/refresh-token", new { });
        refreshed.StatusCode.Should().Be(HttpStatusCode.OK, await refreshed.Content.ReadAsStringAsync());
        var newCookie = refreshed.Headers.GetValues("Set-Cookie").Single(v => v.StartsWith("urbaniq.refresh=")).Split(';')[0];
        (await client.PostAsJsonAsync("/api/v1/Auth/refresh-token", new { })).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        client.DefaultRequestHeaders.Remove("Cookie");
        client.DefaultRequestHeaders.Add("Cookie", newCookie);
        (await client.PostAsJsonAsync("/api/v1/Auth/refresh-token", new { })).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tokens = await db.RefreshTokens.Where(t => t.UserId == userId).ToListAsync();
        tokens.Should().HaveCount(2).And.OnlyContain(t => t.IsRevoked);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InvalidVariantOrExcessStock_LeavesCartUnchanged(bool wrongVariant)
    {
        using var factory = new CustomWebAppFactory();
        using var client = Client(factory);
        client.DefaultRequestHeaders.Add("X-Guest-Cart-Id", Guid.NewGuid().ToString());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var product = await db.Products.Include(p => p.Variants).FirstAsync(p => p.Variants.Any());
        var variant = product.Variants.First();
        variant.Quantity = 1;
        await db.SaveChangesAsync();
        var variantId = wrongVariant ? await db.ProductVariants.Where(v => v.ProductId != product.Id).Select(v => v.Id).FirstAsync() : variant.Id;
        var response = await client.PostAsJsonAsync("/api/v1/Cart/add", new { productId = product.Id, productVariantId = variantId, quantity = wrongVariant ? 1 : 2 });
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var cart = await client.GetFromJsonAsync<JsonElement>("/api/v1/Cart");
        cart.GetProperty("items").GetArrayLength().Should().Be(0);
        await db.Entry(variant).ReloadAsync();
        variant.Quantity.Should().Be(1);
    }
}
