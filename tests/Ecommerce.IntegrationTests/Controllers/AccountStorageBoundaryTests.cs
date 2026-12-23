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

public class AccountStorageBoundaryTests
{
    private static string Email(int length) => new string('a', 64) + "@" + new string('b', length - 69) + ".com";

    [Theory]
    [InlineData("Name", false)]
    [InlineData("Name", true)]
    [InlineData("Email", false)]
    [InlineData("Email", true)]
    public async Task Register_RespectsDatabaseColumnCapacity(string field, bool exceedsCapacity)
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var capacity = db.Model.FindEntityType(typeof(User))!.FindProperty(field)!.GetMaxLength()!.Value;
        var length = capacity + (exceedsCapacity ? 1 : 0);
        var name = field == "Name" ? new string('N', length) : "Storage Test";
        var email = field == "Email" ? Email(length) : $"storage-{Guid.NewGuid():N}@example.invalid";
        var response = await client.PostAsJsonAsync("/api/v1/Auth/register", new { name, email, password = "Isolated123!" });
        response.StatusCode.Should().Be(exceedsCapacity ? HttpStatusCode.BadRequest : HttpStatusCode.OK, "the request must fit the configured database column");
        (await db.Users.AnyAsync(u => u.Email == email)).Should().Be(!exceedsCapacity);
    }

    [Theory]
    [InlineData("Name")]
    [InlineData("Email")]
    public async Task Profile_RejectsValuesExceedingDatabaseCapacityWithoutChangingAccount(string field)
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        var email = $"profile-{Guid.NewGuid():N}@example.invalid";
        await client.PostAsJsonAsync("/api/v1/Auth/register", new { name = "Storage Test", email, password = "Isolated123!" });
        await factory.VerifyEmailAsync(email);
        var login = await client.PostAsJsonAsync("/api/v1/Auth/login", new { email, password = "Isolated123!" });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var capacity = db.Model.FindEntityType(typeof(User))!.FindProperty(field)!.GetMaxLength()!.Value;
        var response = await client.PutAsJsonAsync("/api/v1/Auth/profile", new { name = field == "Name" ? new string('N', capacity + 1) : "Storage Test", email = field == "Email" ? Email(capacity + 1) : email });
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var unchanged = await db.Users.SingleAsync(u => u.Email == email);
        unchanged.Name.Should().Be("Storage Test");
        unchanged.IsEmailVerified.Should().BeTrue();
    }
}
