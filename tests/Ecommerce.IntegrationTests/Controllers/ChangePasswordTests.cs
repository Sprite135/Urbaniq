using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Infrastructure.Data;
using Ecommerce.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.IntegrationTests.Controllers;

public class ChangePasswordTests
{
    [Fact]
    public async Task ChangePassword_RevokesOldSessionsAndAllowsOnlyNewPassword()
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        var email = $"change-{Guid.NewGuid():N}@example.invalid";
        const string oldPassword = "Original123!";
        const string newPassword = "Exclusive456!";
        (await client.PostAsJsonAsync("/api/v1/Auth/register", new { name = "Password Test", email, password = oldPassword })).StatusCode.Should().Be(HttpStatusCode.OK);
        await factory.VerifyEmailAsync(email);
        var login = await client.PostAsJsonAsync("/api/v1/Auth/login", new { email, password = oldPassword });
        var auth = await login.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GetProperty("accessToken").GetString());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == email);
        var oldVersion = user.SessionVersion;
        var secondSession = new Ecommerce.Domain.Entities.RefreshToken { Id = Guid.NewGuid(), UserId = user.UserId, Token = "isolated-second-session", TokenFamily = Guid.NewGuid(), ExpiresAt = DateTime.UtcNow.AddDays(1) };
        db.RefreshTokens.Add(secondSession);
        user.PasswordResetTokenHash = "old-reset-token";
        user.PasswordResetTokenExpiresUtc = DateTime.UtcNow.AddMinutes(5);
        await db.SaveChangesAsync();

        var changed = await client.PostAsJsonAsync("/api/v1/Auth/change-password", new { currentPassword = oldPassword, newPassword });
        changed.StatusCode.Should().Be(HttpStatusCode.OK, await changed.Content.ReadAsStringAsync());
        changed.Headers.GetValues("Set-Cookie").Should().Contain(v => v.StartsWith("urbaniq.refresh=;") && v.Contains("path=/api"));
        (await client.GetAsync("/api/v1/Auth/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        db.ChangeTracker.Clear();
        user = await db.Users.SingleAsync(u => u.Email == email);
        user.SessionVersion.Should().Be(oldVersion + 1);
        user.PasswordResetTokenHash.Should().BeNull();
        user.PasswordResetTokenExpiresUtc.Should().BeNull();
        var sessions = await db.RefreshTokens.Where(t => t.UserId == user.UserId).ToListAsync();
        sessions.Should().HaveCount(2).And.OnlyContain(t => t.IsRevoked);
        BCrypt.Net.BCrypt.Verify(newPassword, user.PasswordHash).Should().BeTrue();
        BCrypt.Net.BCrypt.Verify(oldPassword, user.PasswordHash).Should().BeFalse();
        client.DefaultRequestHeaders.Authorization = null;
        (await client.PostAsJsonAsync("/api/v1/Auth/login", new { email, password = oldPassword })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await client.PostAsJsonAsync("/api/v1/Auth/login", new { email, password = newPassword })).StatusCode.Should().Be(HttpStatusCode.OK);
        factory.Notifications.Invocations.Count(i => i.Method.Name.Contains("PasswordReset")).Should().Be(0);
    }

    [Theory]
    [InlineData("Wrong123!", "Exclusive456!")]
    [InlineData("Original123!", "Original123!")]
    [InlineData("Original123!", "weak")]
    public async Task InvalidChanges_LeavePasswordAndSessionUnchanged(string currentPassword, string newPassword)
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        var email = $"reject-{Guid.NewGuid():N}@example.invalid";
        await client.PostAsJsonAsync("/api/v1/Auth/register", new { name = "Password Test", email, password = "Original123!" });
        await factory.VerifyEmailAsync(email);
        var login = await client.PostAsJsonAsync("/api/v1/Auth/login", new { email, password = "Original123!" });
        var auth = await login.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GetProperty("accessToken").GetString());
        var changed = await client.PostAsJsonAsync("/api/v1/Auth/change-password", new { currentPassword, newPassword });
        changed.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await client.GetAsync("/api/v1/Auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == email);
        BCrypt.Net.BCrypt.Verify("Original123!", user.PasswordHash).Should().BeTrue();
        (await db.RefreshTokens.SingleAsync(t => t.UserId == user.UserId)).IsRevoked.Should().BeFalse();
    }

    [Fact]
    public async Task Anonymous_CannotChangeAnyPassword()
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        (await client.PostAsJsonAsync("/api/v1/Auth/change-password", new { currentPassword = "Original123!", newPassword = "Exclusive456!" })).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
