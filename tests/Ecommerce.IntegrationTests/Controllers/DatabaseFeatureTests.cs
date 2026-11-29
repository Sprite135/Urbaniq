using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.DTOs.Catalog;
using Ecommerce.Application.DTOs.Coupons;
using Ecommerce.Application.Interfaces.Catalog;
using Ecommerce.Application.Interfaces.Coupons;
using Ecommerce.Domain.Entities;
using Ecommerce.Infrastructure.Data;
using Ecommerce.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.IntegrationTests.Controllers;

public class DatabaseFeatureTests
{
    private static async Task<Guid> SignIn(CustomWebAppFactory factory, HttpClient client, bool admin = false)
    {
        var email = $"integrity-{Guid.NewGuid():N}@example.invalid";
        (await client.PostAsJsonAsync("/api/v1/Auth/register", new { name = "Integrity Test", email, password = "Password123!" })).EnsureSuccessStatusCode();
        await factory.VerifyEmailAsync(email);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == email);
        if (admin) { user.Role = Ecommerce.Domain.Enums.UserRole.Admin; await db.SaveChangesAsync(); }
        var auth = await (await client.PostAsJsonAsync("/api/v1/Auth/login", new { email, password = "Password123!" })).Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GetProperty("accessToken").GetString());
        return user.UserId;
    }

    [Fact]
    public async Task Exclusions_AreSavedReturnedEnforcedAndRemoved()
    {
        using var factory = new CustomWebAppFactory(); using var client = factory.CreateClient();
        await SignIn(factory, client, true);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var productId = await db.Products.Select(p => p.Id).FirstAsync();
        var response = await client.PostAsJsonAsync("/api/v1/Coupon", new { code = "EXCLUDE10", discountType = 1, value = 10, excludedProductIds = new[] { productId } });
        response.EnsureSuccessStatusCode(); var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("couponId").GetInt32();
        body.GetProperty("excludedProductIds")[0].GetGuid().Should().Be(productId);
        var preview = await (await client.PostAsJsonAsync("/api/v1/Coupon/validate-coupon", new { code = "EXCLUDE10", cartTotal = 100, productIds = new[] { productId } })).Content.ReadFromJsonAsync<JsonElement>();
        preview.GetProperty("isValid").GetBoolean().Should().BeFalse();
        var list = await (await client.GetAsync("/api/v1/Coupon")).Content.ReadFromJsonAsync<JsonElement>();
        list.GetProperty("items").EnumerateArray().Single(x => x.GetProperty("couponId").GetInt32() == id).GetProperty("excludedProductIds").GetArrayLength().Should().Be(1);
        (await client.PutAsJsonAsync($"/api/v1/Coupon/{id}", new { excludedProductIds = Array.Empty<Guid>() })).EnsureSuccessStatusCode();
        preview = await (await client.PostAsJsonAsync("/api/v1/Coupon/validate-coupon", new { code = "EXCLUDE10", cartTotal = 100, productIds = new[] { productId } })).Content.ReadFromJsonAsync<JsonElement>();
        preview.GetProperty("isValid").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task InvalidCouponProductReferences_AreRejectedWithoutCreatingCoupon()
    {
        using var factory = new CustomWebAppFactory(); using var client = factory.CreateClient();
        await SignIn(factory, client, true);
        (await client.PostAsJsonAsync("/api/v1/Coupon", new { code = "MISSINGPRODUCT", discountType = 1, value = 10, excludedProductIds = new[] { Guid.NewGuid() } })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var scope = factory.Services.CreateScope();
        (await scope.ServiceProvider.GetRequiredService<AppDbContext>().Coupons.AnyAsync(c => c.Code == "MISSINGPRODUCT")).Should().BeFalse();
    }

    [Fact]
    public async Task AutomaticRules_RequireAdminAndRejectUnsupportedConditions()
    {
        using var factory = new CustomWebAppFactory(); using var client = factory.CreateClient();
        await SignIn(factory, client);
        (await client.GetAsync("/api/v1/AutoCouponRule")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await SignIn(factory, client, true);
        foreach (var condition in new[] { 2, 3, 4 })
            (await client.PostAsJsonAsync("/api/v1/AutoCouponRule", new { name = "Unsupported", triggerType = condition, couponPrefix = "BAD", discountType = 1, discountValue = 10, validityDays = 30 })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AutomaticBenefit_IsIdempotentAndRestrictedToItsOwner()
    {
        using var factory = new CustomWebAppFactory(); using var admin = factory.CreateClient();
        await SignIn(factory, admin, true);
        var created = await admin.PostAsJsonAsync("/api/v1/AutoCouponRule", new { name = "Primera compra", triggerType = 1, couponPrefix = "NEW", discountType = 1, discountValue = 10, validityDays = 30 });
        created.EnsureSuccessStatusCode(); var ruleId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("ruleId").GetInt32();
        using var customer = factory.CreateClient(); var userId = await SignIn(factory, customer);
        var codes = await (await customer.PostAsync("/api/v1/Coupon/claim-automatic", null)).Content.ReadFromJsonAsync<string[]>();
        codes.Should().ContainSingle();
        var again = await (await customer.PostAsync("/api/v1/Coupon/claim-automatic", null)).Content.ReadFromJsonAsync<string[]>();
        again.Should().Equal(codes!);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Coupons.CountAsync(c => c.AutoCouponRuleId == ruleId && c.AssignedUserId == userId)).Should().Be(1);
        using var other = factory.CreateClient(); await SignIn(factory, other);
        var invalid = await (await other.PostAsJsonAsync("/api/v1/Coupon/validate-coupon", new { code = codes![0], cartTotal = 100 })).Content.ReadFromJsonAsync<JsonElement>();
        invalid.GetProperty("isValid").GetBoolean().Should().BeFalse();
        var available = await (await other.GetAsync("/api/v1/Coupon/available?cartTotal=100")).Content.ReadFromJsonAsync<JsonElement>();
        available.EnumerateArray().Should().NotContain(c => c.GetProperty("code").GetString() == codes![0]);
        (await admin.DeleteAsync($"/api/v1/AutoCouponRule/{ruleId}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await (await customer.PostAsync("/api/v1/Coupon/claim-automatic", null)).Content.ReadFromJsonAsync<string[]>()).Should().BeEmpty();
    }

    [Fact]
    public async Task AutomaticRules_EnforcePaidHistoryEventDatesAndRealCartMinimum()
    {
        using var factory = new CustomWebAppFactory(); using var client = factory.CreateClient(); var userId = await SignIn(factory, client);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var automatic = scope.ServiceProvider.GetRequiredService<IAutoCouponService>();
        var first = await automatic.CreateAutoCouponRuleAsync(new() { Name = "First", TriggerType = 1, CouponPrefix = "FIRST", DiscountType = 1, DiscountValue = 10 });
        var address = await db.Addresses.FirstOrDefaultAsync();
        db.Orders.Add(new Order { OrderId = Guid.NewGuid(), UserId = userId, AddressId = address?.AddressId, IsPaid = true, PaymentMethod = "cod", TransactionId = Guid.NewGuid().ToString() }); await db.SaveChangesAsync();
        (await automatic.GenerateCouponForUserAsync(first.RuleId, userId)).Should().BeNull();
        var future = await automatic.CreateAutoCouponRuleAsync(new() { Name = "Future", TriggerType = 5, CouponPrefix = "EVENT", DiscountType = 1, DiscountValue = 10, EventStartDate = DateTime.UtcNow.AddDays(1), EventEndDate = DateTime.UtcNow.AddDays(2) });
        (await automatic.GenerateCouponForUserAsync(future.RuleId, userId)).Should().BeNull();
        var minimum = await automatic.CreateAutoCouponRuleAsync(new() { Name = "Minimum", TriggerType = 6, CouponPrefix = "MIN", DiscountType = 2, DiscountValue = 5, MinimumPurchaseAmount = 100 });
        (await automatic.GenerateCouponForUserAsync(minimum.RuleId, userId)).Should().BeNull();
        var cart = await db.Carts.SingleOrDefaultAsync(c => c.UserId == userId);
        if (cart == null) { cart = new Cart { CartId = Guid.NewGuid(), UserId = userId }; db.Carts.Add(cart); await db.SaveChangesAsync(); } var product = await db.Products.Include(p => p.Variants).FirstAsync(p => p.Price - p.Discount >= 100 && p.Variants.Any());
        db.CartItems.Add(new CartItem { CartId = cart.CartId, ProductId = product.Id, ProductVariantId = product.Variants.First().Id, Quantity = 1, SelectedSize = product.Variants.First().Size, SelectedColor = product.Variants.First().Color }); await db.SaveChangesAsync();
        (await automatic.GenerateCouponForUserAsync(minimum.RuleId, userId)).Should().NotBeNull();
    }

    [Fact]
    public async Task Specifications_CanBeCreatedUpdatedAndCleared_AndImagesArePersisted()
    {
        using var factory = new CustomWebAppFactory(); using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IProductService>();
        var category = await db.Categories.FirstAsync();
        var dto = new CreateProductRequestDto { ProductName = "Specification Test", CategoryId = category.CategoryId, Price = 100, Description = "Test", DeliverableZones = "", SpecificationsJson = "{\"Memoria\":\"16 GB\",\"Procesador\":\"i5\"}", Variants = new() { new() { Size = "Standard", Color = "Black", Quantity = 2 } } };
        var file = new FormFile(new MemoryStream(new byte[] { 1, 2, 3 }), 0, 3, "images", "test.png") { Headers = new HeaderDictionary(), ContentType = "image/png" };
        await service.AddProductAsync(dto, new[] { file });
        var product = await db.Products.Include(p => p.Specifications).Include(p => p.ProductImages).SingleAsync(p => p.ProductName == dto.ProductName);
        product.Specifications.Should().HaveCount(2); product.ProductImages.Should().ContainSingle();
        var detail = await service.GetProductByIdAsync(product.Id); detail.Specifications["Memoria"].Should().Be("16 GB");
        dto.RetainedImageUrls = product.ProductImages.Select(x => x.ImageUrl).ToList();
        dto.SpecificationsJson = "{\"Memoria\":\"32 GB\"}";
        (await service.UpdateProductAsync(product.Id, dto, Array.Empty<IFormFile>())).Should().BeTrue();
        (await service.GetProductByIdAsync(product.Id)).Specifications.Should().BeEquivalentTo(new Dictionary<string, string> { ["Memoria"] = "32 GB" });
        dto.SpecificationsJson = "{}"; await service.UpdateProductAsync(product.Id, dto, Array.Empty<IFormFile>());
        (await service.GetProductBySlugAsync(product.Slug))!.Specifications.Should().BeEmpty();
    }

    [Theory]
    [InlineData("bad json")]
    [InlineData("{\"RAM\":\"16 GB\",\" ram \":\"32 GB\"}")]
    public async Task InvalidSpecifications_DoNotCreateProduct(string json)
    {
        using var factory = new CustomWebAppFactory(); using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); var service = scope.ServiceProvider.GetRequiredService<IProductService>();
        var dto = new CreateProductRequestDto { ProductName = "Invalid specs", CategoryId = await db.Categories.Select(c => c.CategoryId).FirstAsync(), SpecificationsJson = json };
        var file = new FormFile(new MemoryStream(new byte[] { 1 }), 0, 1, "images", "test.png");
        await Assert.ThrowsAsync<ArgumentException>(() => service.AddProductAsync(dto, new[] { file }));
        (await db.Products.AnyAsync(p => p.ProductName == dto.ProductName)).Should().BeFalse();
    }
}
