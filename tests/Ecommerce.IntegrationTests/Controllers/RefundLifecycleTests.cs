using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.Interfaces.Orders;
using Ecommerce.Domain.Entities;
using Ecommerce.Domain.Enums;
using Ecommerce.Infrastructure.Data;
using Ecommerce.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.IntegrationTests.Controllers;

public class RefundLifecycleTests
{
    [Theory]
    [InlineData(50, OrderStatus.Shipped)]
    [InlineData(100, OrderStatus.Refunded)]
    public async Task RefundAfterPartialRefundAndShipping_DoesNotRestoreStockOrRegressShipment(decimal total, OrderStatus expected)
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        var email = $"refund-{Guid.NewGuid():N}@example.invalid";
        await client.PostAsJsonAsync("/api/v1/Auth/register", new { name = "Refund Test", email, password = "Isolated123!" });
        await factory.VerifyEmailAsync(email);
        Guid orderId, productId, variantId;
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.Email == email);
            user.Role = UserRole.Admin;
            var product = await db.Products.Include(p => p.Variants).FirstAsync(p => p.Variants.Any());
            var variant = product.Variants.First();
            product.Quantity = 3; variant.Quantity = 3;
            productId = product.Id; variantId = variant.Id;
            var order = new Order { OrderId = Guid.NewGuid(), UserId = user.UserId, PaymentMethod = "cod", IsPaid = true, OrderStatus = OrderStatus.Processing, TotalPrice = 100, TransactionId = Guid.NewGuid().ToString(), OrderDate = DateTime.UtcNow, AddressSnapshotJson = "{}", OrderItems = [new OrderItem { OrderItemId = Guid.NewGuid(), ProductId = product.Id, ProductVariantId = variant.Id, Quantity = 2, SelectedSize = variant.Size, SelectedColor = variant.Color, UnitPrice = 50, TotalPrice = 100 }] };
            orderId = order.OrderId;
            db.Orders.Add(order);
            await db.SaveChangesAsync();
        }
        var login = await client.PostAsJsonAsync("/api/v1/Auth/login", new { email, password = "Isolated123!" });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString());
        var partial = await client.PostAsJsonAsync($"/api/v1/Order/{orderId}/refund", new { totalRefundedAmount = 25, reason = "Offline refund in isolated test", offlineTransferConfirmed = true });
        partial.StatusCode.Should().Be(HttpStatusCode.OK, await partial.Content.ReadAsStringAsync());
        var shipped = await client.PutAsJsonAsync($"/api/v1/Order/change-status/{orderId}", new { status = "Shipped" });
        shipped.StatusCode.Should().Be(HttpStatusCode.OK, await shipped.Content.ReadAsStringAsync());
        using var verification = factory.Services.CreateScope();
        var context = verification.ServiceProvider.GetRequiredService<AppDbContext>();
        var persisted = await context.Orders.SingleAsync(o => o.OrderId == orderId);
        persisted.StatusBeforeRefund = OrderStatus.Processing; // Old records can retain this historical value.
        await context.SaveChangesAsync();
        var service = verification.ServiceProvider.GetRequiredService<IOrderService>();
        await service.RecordRefundAsync(persisted.TransactionId, total);
        await service.RecordRefundAsync(persisted.TransactionId, total);
        context.ChangeTracker.Clear();
        var final = await context.Orders.SingleAsync(o => o.OrderId == orderId);
        final.OrderStatus.Should().Be(expected);
        final.RefundedAmount.Should().Be(total);
        final.StatusBeforeRefund.Should().BeNull();
        final.StockRestored.Should().BeFalse();
        (await context.Products.SingleAsync(p => p.Id == productId)).Quantity.Should().Be(3);
        (await context.ProductVariants.SingleAsync(v => v.Id == variantId)).Quantity.Should().Be(3);
    }
}

