using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.DTOs.Payment;
using Ecommerce.Application.Interfaces.Payment;
using Ecommerce.Domain.Entities;
using Ecommerce.Domain.Enums;
using Ecommerce.Infrastructure.Data;
using Ecommerce.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Ecommerce.IntegrationTests.Controllers;

public class MercadoPagoReturnTests
{
    [Theory]
    [InlineData("approved", 115, true, true)]
    [InlineData("in_process", 115, true, false)]
    [InlineData("rejected", 115, true, false)]
    [InlineData("approved", 1, false, false)]
    public async Task InlineCardPayment_RequiresMatchingAmountAndProviderApproval(
        string status, decimal displayedAmount, bool sendsPayment, bool shouldPay)
    {
        var gateway = new Mock<IMercadoPagoService>();
        gateway.SetupGet(g => g.IsSandboxMode).Returns(true);
        gateway.SetupGet(g => g.PublicKey).Returns("TEST-public");
        using var factory = new CustomWebAppFactory();
        using var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IMercadoPagoService>();
            services.AddSingleton(gateway.Object);
        }));
        using var client = app.CreateClient();
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var email = $"inline-{Guid.NewGuid():N}@example.invalid";
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Users.Add(new User
            {
                UserId = userId, Name = "Sandbox Inline", Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Isolated123!"), Role = UserRole.User, IsEmailVerified = true
            });
            db.Orders.Add(new Order
            {
                OrderId = orderId, UserId = userId, PaymentMethod = "mercadopago-card", OrderStatus = OrderStatus.Pending,
                TotalPrice = 115, TransactionId = Guid.NewGuid().ToString(), AddressSnapshotJson = "{}",
                OrderDate = DateTime.UtcNow, PaymentDueAtUtc = DateTime.UtcNow.AddMinutes(30)
            });
            await db.SaveChangesAsync();
        }
        gateway.Setup(g => g.CreateCardPaymentAsync(It.IsAny<MercadoPagoCardRequestDto>(), 115m, orderId))
            .ReturnsAsync(new MercadoPagoPaymentDto
            {
                PaymentId = "12345", Status = status, TransactionAmount = 115, CurrencyId = "PEN",
                ExternalReference = orderId.ToString()
            });
        var login = await client.PostAsJsonAsync("/api/v1/Auth/login", new { email, password = "Isolated123!" });
        login.EnsureSuccessStatusCode();
        var auth = await login.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GetProperty("accessToken").GetString());
        var result = await client.PostAsJsonAsync("/api/v1/Payment/mercadopago/card", new
        {
            orderId, expectedAmount = displayedAmount, token = "isolated-token", paymentMethodId = "visa", paymentType = "credit_card", installments = 1,
            email = "buyer@example.com"
        });

        result.IsSuccessStatusCode.Should().Be(sendsPayment);
        if (sendsPayment)
        {
            var body = await result.Content.ReadFromJsonAsync<JsonElement>();
            body.GetProperty("status").GetString().Should().Be(status);
            body.GetProperty("isPaid").GetBoolean().Should().Be(shouldPay);
        }
        gateway.Verify(g => g.CreateCardPaymentAsync(It.IsAny<MercadoPagoCardRequestDto>(), It.IsAny<decimal>(),
            It.IsAny<Guid>()), sendsPayment ? Times.Once() : Times.Never());
        using var verification = app.Services.CreateScope();
        var order = await verification.ServiceProvider.GetRequiredService<AppDbContext>().Orders.SingleAsync(o => o.OrderId == orderId);
        order.IsPaid.Should().Be(shouldPay);
        order.OrderStatus.Should().Be(shouldPay ? OrderStatus.Processing : OrderStatus.Pending);
    }

    [Theory]
    [InlineData("approved", 115, "PEN", true, true, true)]
    [InlineData("pending", 115, "PEN", true, true, false)]
    [InlineData("approved", 1, "PEN", true, true, false)]
    [InlineData("approved", 115, "USD", true, true, false)]
    [InlineData("approved", 115, "PEN", false, true, false)]
    [InlineData("approved", 115, "PEN", true, false, false)]
    public async Task Return_VerifiesProviderAndOwnershipBeforeMarkingPaid(string status, decimal amount,
        string currency, bool matchingReference, bool owner, bool shouldPay)
    {
        var gateway = new Mock<IMercadoPagoService>();
        using var factory = new CustomWebAppFactory();
        using var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IMercadoPagoService>();
            services.AddSingleton(gateway.Object);
        }));
        using var client = app.CreateClient();
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var email = $"return-{Guid.NewGuid():N}@example.invalid";
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Users.Add(new User { UserId = userId, Name = "Sandbox Return", Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Isolated123!"), Role = UserRole.User, IsEmailVerified = true });
            db.Orders.Add(new Order { OrderId = orderId, UserId = owner ? userId : Guid.NewGuid(),
                PaymentMethod = "mercadopago", OrderStatus = OrderStatus.Pending, TotalPrice = 115,
                TransactionId = Guid.NewGuid().ToString(), AddressSnapshotJson = "{}", OrderDate = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }
        gateway.Setup(g => g.GetPaymentAsync("12345")).ReturnsAsync(new MercadoPagoPaymentDto {
            PaymentId = "12345", Status = status, TransactionAmount = amount, CurrencyId = currency,
            ExternalReference = (matchingReference ? orderId : Guid.NewGuid()).ToString() });
        var login = await client.PostAsJsonAsync("/api/v1/Auth/login", new { email, password = "Isolated123!" });
        login.EnsureSuccessStatusCode();
        var auth = await login.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GetProperty("accessToken").GetString());
        var result = await client.PostAsJsonAsync("/api/v1/Payment/mercadopago/verify?payment=approved", new { orderId, paymentId = "12345" });
        if (owner && matchingReference && amount == 115 && currency == "PEN")
            result.StatusCode.Should().Be(HttpStatusCode.OK, await result.Content.ReadAsStringAsync());
        else result.IsSuccessStatusCode.Should().BeFalse();
        if (!owner) gateway.Verify(g => g.GetPaymentAsync(It.IsAny<string>()), Times.Never);
        using var verification = app.Services.CreateScope();
        var persisted = await verification.ServiceProvider.GetRequiredService<AppDbContext>().Orders.SingleAsync(o => o.OrderId == orderId);
        persisted.IsPaid.Should().Be(shouldPay);
        persisted.OrderStatus.Should().Be(shouldPay ? OrderStatus.Processing : OrderStatus.Pending);
    }
}
