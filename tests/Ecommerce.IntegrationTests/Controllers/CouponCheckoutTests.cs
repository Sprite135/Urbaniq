using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Domain.Entities;
using Ecommerce.Infrastructure.Data;
using Ecommerce.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.IntegrationTests.Controllers;

public class CouponCheckoutTests
{
    [Fact]
    public async Task CouponAdministration_RejectsInvalidAmountsDatesAndUnsupportedTypes()
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        var email = $"admin-coupon-{Guid.NewGuid():N}@example.invalid";
        await client.PostAsJsonAsync("/api/v1/Auth/register", new { name = "Admin Test", email, password = "Password123!" });
        await factory.VerifyEmailAsync(email);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == email);
        user.Role = Ecommerce.Domain.Enums.UserRole.Admin;
        await db.SaveChangesAsync();
        var auth = await (await client.PostAsJsonAsync("/api/v1/Auth/login", new { email, password = "Password123!" })).Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GetProperty("accessToken").GetString());
        foreach (var data in new object[] {
            new { code = "BADPERCENT", discountType = 1, value = 101 },
            new { code = "BADTYPE", discountType = 3, value = 10 },
            new { code = "BADDATE", discountType = 2, value = 10, startDate = DateTime.UtcNow.AddDays(2), endDate = DateTime.UtcNow.AddDays(1) }
        })
            (await client.PostAsJsonAsync("/api/v1/Coupon", data)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var created = await client.PostAsJsonAsync("/api/v1/Coupon", new { code = "VALID10", discountType = 1, value = 10 });
        created.StatusCode.Should().Be(HttpStatusCode.OK);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("couponId").GetInt32();
        foreach (var data in new object[] { new { value = -1 }, new { value = 101 }, new { discountType = 4 }, new { maxUsesPerUser = 0 } })
            (await client.PutAsJsonAsync($"/api/v1/Coupon/{id}", data)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await db.Coupons.AsNoTracking().SingleAsync(c => c.CouponId == id)).Value.Should().Be(10);
    }

    [Fact]
    public async Task CouponPreview_EnforcesRestrictionsAndAuthenticatedUsage_AndOrderAppliesDiscount()
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        var email = $"coupon-{Guid.NewGuid():N}@example.invalid";
        (await client.PostAsJsonAsync("/api/v1/Auth/register", new { name = "Coupon Test", email, password = "Password123!" })).StatusCode.Should().Be(HttpStatusCode.OK);
        await factory.VerifyEmailAsync(email);
        var login = await client.PostAsJsonAsync("/api/v1/Auth/login", new { email, password = "Password123!" });
        var auth = await login.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GetProperty("accessToken").GetString());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == email);
        var product = await db.Products.Include(p => p.Variants).FirstAsync(p => p.Variants.Any(v => v.Quantity > 2));
        var variant = product.Variants.First(v => v.Quantity > 2);
        var coupon = new Coupon { Code = "REVIEW10", DiscountType = CouponDiscountType.Percentage, Value = 10, StartDate = DateTime.UtcNow.AddDays(-1), EndDate = DateTime.UtcNow.AddDays(1), MaxUsesPerUser = 1 };
        coupon.CouponCategories.Add(new CouponCategory { CategoryId = product.CategoryId });
        coupon.CouponProducts.Add(new CouponProduct { ProductId = product.Id });
        db.Coupons.Add(coupon);
        await db.SaveChangesAsync();
        var subtotal = product.Price - product.Discount;

        async Task<JsonElement> Preview(Guid[] products, Guid? suppliedUser = null)
        {
            var response = await client.PostAsJsonAsync("/api/v1/Coupon/validate-coupon", new { code = coupon.Code, cartTotal = subtotal, productIds = products, categoryIds = Array.Empty<int>(), userId = suppliedUser });
            response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }
        (await Preview([])).GetProperty("isValid").GetBoolean().Should().BeFalse("omitting applicable products cannot bypass restrictions");
        var expectedDiscount = Math.Round(subtotal * .1m, 2);
        (await Preview([product.Id])).GetProperty("discountAmount").GetDecimal().Should().Be(expectedDiscount);

        (await client.PostAsJsonAsync("/api/v1/Address/add", new { fullName = "Coupon Test", phoneNumber = "900000002", department = "Lima", province = "Lima", district = "Miraflores", deliveryZone = "LimaMetropolitana", houseName = "Prueba 123", place = "Lima", reference = "Prueba", landMark = "Prueba" })).StatusCode.Should().Be(HttpStatusCode.OK);
        var addressId = await db.Addresses.Where(a => a.UserId == user.UserId).Select(a => a.AddressId).FirstAsync();
        (await client.PostAsJsonAsync("/api/v1/Cart/add", new { productId = product.Id, productVariantId = variant.Id, quantity = 1 })).StatusCode.Should().Be(HttpStatusCode.OK);
        var placed = await client.PostAsJsonAsync("/api/v1/Order/place-order", new { addressId, transactionId = Guid.NewGuid().ToString(), paymentMethod = "cod", couponCode = coupon.Code });
        placed.StatusCode.Should().Be(HttpStatusCode.OK, await placed.Content.ReadAsStringAsync());
        var orderId = (await placed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("orderId").GetGuid();
        var order = await db.Orders.AsNoTracking().SingleAsync(o => o.OrderId == orderId);
        order.CouponCode.Should().Be(coupon.Code);
        order.CouponDiscount.Should().Be(expectedDiscount);
        order.TotalPrice.Should().Be(subtotal - order.CouponDiscount + order.ShippingCost);
        (await Preview([product.Id], Guid.NewGuid())).GetProperty("isValid").GetBoolean().Should().BeFalse("a forged user ID cannot bypass the actual customer's usage limit");
        var historyResponse = await client.GetAsync("/api/v1/Coupon/history");
        historyResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var history = await historyResponse.Content.ReadFromJsonAsync<JsonElement>();
        history[0].GetProperty("couponCode").GetString().Should().Be(coupon.Code);
        history[0].TryGetProperty("coupon", out _).Should().BeFalse("entity navigation graphs must not leak into the response");
        db.ChangeTracker.Clear();
        var reusableCoupon = await db.Coupons.SingleAsync(c => c.Code == coupon.Code);
        reusableCoupon.MaxUsesPerUser = 2;
        await db.SaveChangesAsync();
        var available = await client.GetAsync($"/api/v1/Coupon/available?cartTotal={subtotal.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        available.StatusCode.Should().Be(HttpStatusCode.OK);
        (await available.Content.ReadAsStringAsync()).Should().Contain(coupon.Code, "a coupon permitting two uses must still be listed after its first use");
    }
}
