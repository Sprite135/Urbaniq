using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ecommerce.Application.DTOs.Identity;
using Ecommerce.Application.Interfaces.Identity;
using Ecommerce.Domain.Entities;
using Ecommerce.Infrastructure.Data;
using Ecommerce.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.IntegrationTests.Controllers;

public class CouponAndRecoveryBoundaryTests
{
    [Theory]
    [InlineData("expired")]
    [InlineData("future")]
    [InlineData("inactive")]
    [InlineData("deleted")]
    [InlineData("exhausted")]
    [InlineData("minimum")]
    public async Task IneligibleCoupon_IsRejectedWithoutRecordingUsage(string condition)
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var coupon = new Coupon { Code = "BOUNDARY10", DiscountType = CouponDiscountType.Percentage, Value = 10, StartDate = DateTime.UtcNow.AddDays(-2), EndDate = DateTime.UtcNow.AddDays(2) };
        switch (condition) {
            case "expired": coupon.EndDate = DateTime.UtcNow.AddDays(-1); break;
            case "future": coupon.StartDate = DateTime.UtcNow.AddDays(1); break;
            case "inactive": coupon.IsActive = false; break;
            case "deleted": coupon.IsDeleted = true; break;
            case "exhausted": coupon.MaxUses = 1; coupon.UsesCount = 1; break;
            case "minimum": coupon.MinOrderAmount = 200; break;
        }
        db.Coupons.Add(coupon);
        await db.SaveChangesAsync();
        var response = await client.PostAsJsonAsync("/api/v1/Coupon/validate-coupon", new { code = coupon.Code, cartTotal = 100, productIds = Array.Empty<Guid>() });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isValid").GetBoolean().Should().BeFalse();
        (await db.CouponUsers.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task FixedCoupon_CannotDiscountMoreThanTheCartTotal()
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Coupons.Add(new Coupon { Code = "CAP100", DiscountType = CouponDiscountType.FixedAmount, Value = 100, StartDate = DateTime.UtcNow.AddDays(-1), EndDate = DateTime.UtcNow.AddDays(1) });
        await db.SaveChangesAsync();
        var response = await client.PostAsJsonAsync("/api/v1/Coupon/validate-coupon", new { code = " cap100 ", cartTotal = 19.99m });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        result.GetProperty("isValid").GetBoolean().Should().BeTrue();
        result.GetProperty("discountAmount").GetDecimal().Should().Be(19.99m);
    }

    [Fact]
    public async Task RecoveryCode_LocksAfterFiveWrongAttemptsAndCannotBeUsedAfterLock()
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        var email = $"locked-{Guid.NewGuid():N}@example.invalid";
        await client.PostAsJsonAsync("/api/v1/Auth/register", new { name = "Recovery Test", email, password = "Isolated123!" });
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == email);
        user.PasswordResetTokenHash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes("123456")));
        user.PasswordResetTokenExpiresUtc = DateTime.UtcNow.AddMinutes(5);
        await db.SaveChangesAsync();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        for (var i = 0; i < 5; i++)
            (await auth.VerifyOtpAsync(new VerifyOtpRequestDto { Email = email, Code = "999999" })).Should().BeFalse();
        (await auth.VerifyOtpAsync(new VerifyOtpRequestDto { Email = email, Code = "123456" })).Should().BeFalse();
        await db.Entry(user).ReloadAsync();
        user.PasswordResetTokenHash.Should().BeNull();
        user.PasswordResetLockedUntilUtc.Should().BeAfter(DateTime.UtcNow);
        BCrypt.Net.BCrypt.Verify("Isolated123!", user.PasswordHash).Should().BeTrue();
    }

    [Fact]
    public async Task UsedRecoveryCode_CannotResetPasswordTwice()
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        var email = $"once-{Guid.NewGuid():N}@example.invalid";
        await client.PostAsJsonAsync("/api/v1/Auth/register", new { name = "Recovery Test", email, password = "Isolated123!" });
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == email);
        user.PasswordResetTokenHash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes("123456")));
        user.PasswordResetTokenExpiresUtc = DateTime.UtcNow.AddMinutes(5);
        await db.SaveChangesAsync();
        var reset = new { email, code = "123456", newPassword = "Exclusive456!" };
        (await client.PostAsJsonAsync("/api/v1/Auth/reset-password", reset)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.PostAsJsonAsync("/api/v1/Auth/reset-password", new { email, code = "123456", newPassword = "Other789!" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await db.Entry(user).ReloadAsync();
        BCrypt.Net.BCrypt.Verify("Exclusive456!", user.PasswordHash).Should().BeTrue();
    }
}
