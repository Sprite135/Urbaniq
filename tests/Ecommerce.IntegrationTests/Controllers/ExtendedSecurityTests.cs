using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Ecommerce.Api.Services;
using Ecommerce.Domain.Entities;
using Ecommerce.Domain.Enums;
using Ecommerce.Infrastructure.Data;
using Ecommerce.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.IntegrationTests.Controllers;

public class ExtendedSecurityTests
{
    private static async Task<Guid> SignIn(CustomWebAppFactory factory, HttpClient client)
    {
        var email = $"extended-{Guid.NewGuid():N}@example.invalid";
        var registered = await client.PostAsJsonAsync("/api/v1/Auth/register", new { name = "Security Test", email, password = "Isolated123!" });
        registered.StatusCode.Should().Be(HttpStatusCode.OK);
        await factory.VerifyEmailAsync(email);
        var response = await client.PostAsJsonAsync("/api/v1/Auth/login", new { email, password = "Isolated123!" });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GetProperty("accessToken").GetString());
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Users.Where(u => u.Email == email).Select(u => u.UserId).SingleAsync();
    }

    private static Order SeedOrder(AppDbContext db, Guid owner)
    {
        var order = new Order { OrderId = Guid.NewGuid(), UserId = owner, TransactionId = Guid.NewGuid().ToString(), PaymentMethod = "yape", TotalPrice = 20, OrderDate = DateTime.UtcNow, AddressSnapshotJson = "{}" };
        db.Orders.Add(order);
        return order;
    }

    private static MultipartFormDataContent Upload(Guid orderId, string name, byte[] bytes)
    {
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(bytes), "file", name);
        form.Add(new StringContent(orderId.ToString()), "orderId");
        return form;
    }

    [Fact]
    public async Task OtherCustomer_CannotReadOrModifyOrderOrItsPayment()
    {
        using var factory = new CustomWebAppFactory();
        using var owner = factory.CreateClient();
        using var other = factory.CreateClient();
        var ownerId = await SignIn(factory, owner);
        await SignIn(factory, other);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var order = SeedOrder(db, ownerId);
        await db.SaveChangesAsync();
        (await other.GetAsync($"/api/v1/Order/{order.OrderId}")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await other.PostAsJsonAsync($"/api/v1/Order/{order.OrderId}/cancel", new { reason = "Foreign cancellation" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await other.PostAsJsonAsync($"/api/v1/Order/{order.OrderId}/return-request", new { reason = "Foreign return" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await other.PostAsJsonAsync($"/api/v1/Order/{order.OrderId}/voucher", new { approvalCode = "123456" })).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await other.PostAsync($"/api/v1/Order/{order.OrderId}/mark-paid", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await other.PutAsJsonAsync($"/api/v1/Order/change-status/{order.OrderId}", new { status = "Delivered" })).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var upload = Upload(order.OrderId, "receipt.pdf", Encoding.ASCII.GetBytes("%PDF-1.4\n%%EOF"));
        (await other.PostAsync("/api/v1/Payment/upload-voucher", upload)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await db.Entry(order).ReloadAsync();
        order.OrderStatus.Should().Be(OrderStatus.Pending);
        order.IsPaid.Should().BeFalse();
        order.PaymentReceiptUrl.Should().BeNull();
        order.PaymentApprovalCode.Should().BeNull();
        (await owner.GetAsync($"/api/v1/Order/{order.OrderId}")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("receipt.html", "html")]
    [InlineData("receipt.png", "html")]
    [InlineData("receipt.pdf", "empty")]
    [InlineData("receipt.pdf", "oversize")]
    [InlineData("receipt.webp", "fakewebp")]
    public async Task InvalidReceipts_AreRejectedWithoutChangingOrder(string name, string content)
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        var ownerId = await SignIn(factory, client);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var order = SeedOrder(db, ownerId);
        await db.SaveChangesAsync();
        var bytes = content switch {
            "empty" => Array.Empty<byte>(),
            "oversize" => new byte[5 * 1024 * 1024 + 1],
            "fakewebp" => Encoding.ASCII.GetBytes("RIFF1234NOTP"),
            _ => Encoding.ASCII.GetBytes("<html><script>alert('not an image')</script></html>")
        };
        using var form = Upload(order.OrderId, name, bytes);
        (await client.PostAsync("/api/v1/Payment/upload-voucher", form)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await db.Entry(order).ReloadAsync();
        order.PaymentReceiptUrl.Should().BeNull();
        order.IsPaid.Should().BeFalse();
    }

    [Fact]
    public async Task ReceiptDownload_IsPrivateAndAnotherCustomerCannotReuseIt()
    {
        using var factory = new CustomWebAppFactory();
        using var owner = factory.CreateClient();
        using var other = factory.CreateClient();
        using var anonymous = factory.CreateClient();
        var ownerId = await SignIn(factory, owner);
        var otherId = await SignIn(factory, other);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var order = SeedOrder(db, ownerId);
        var otherOrder = SeedOrder(db, otherId);
        await db.SaveChangesAsync();
        var bytes = Encoding.ASCII.GetBytes("%PDF-1.4\n%%EOF");
        using var form = Upload(order.OrderId, "receipt.pdf", bytes);
        var response = await owner.PostAsync("/api/v1/Payment/upload-voucher", form);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var url = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!;
        var path = Path.Combine(scope.ServiceProvider.GetRequiredService<PaymentReceiptStorage>().DirectoryPath, Path.GetFileName(url));
        try
        {
            (await anonymous.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await other.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await other.PostAsJsonAsync($"/api/v1/Order/{otherOrder.OrderId}/voucher", new { url })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
            var download = await owner.GetAsync(url);
            download.StatusCode.Should().Be(HttpStatusCode.OK);
            download.Headers.CacheControl!.NoStore.Should().BeTrue();
            download.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
            (await download.Content.ReadAsByteArrayAsync()).Should().Equal(bytes);
            await db.Entry(otherOrder).ReloadAsync();
            otherOrder.PaymentReceiptUrl.Should().BeNull();
        }
        finally { File.Delete(path); File.Delete(path + ".owner"); }
    }

    [Fact]
    public async Task ForgedPasswordChangeUserId_CannotTargetAnotherAccount()
    {
        using var factory = new CustomWebAppFactory();
        using var owner = factory.CreateClient();
        using var other = factory.CreateClient();
        var ownerId = await SignIn(factory, owner);
        var otherId = await SignIn(factory, other);
        var response = await owner.PostAsJsonAsync("/api/v1/Auth/change-password", new { userId = otherId, currentPassword = "Isolated123!", newPassword = "Exclusive456!" });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await other.GetAsync("/api/v1/Auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var target = await db.Users.SingleAsync(u => u.UserId == otherId);
        BCrypt.Net.BCrypt.Verify("Isolated123!", target.PasswordHash).Should().BeTrue();
        var changed = await db.Users.SingleAsync(u => u.UserId == ownerId);
        BCrypt.Net.BCrypt.Verify("Exclusive456!", changed.PasswordHash).Should().BeTrue();
    }
}
