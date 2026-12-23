using System.Net;
using System.Text;
using Ecommerce.IntegrationTests.Fixtures;
using FluentAssertions;

namespace Ecommerce.IntegrationTests.Controllers;

public class PaymentWebhookInputTests
{
    [Theory]
    [InlineData("")]
    [InlineData("{invalid")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{\"type\":123}")]
    [InlineData("{\"type\":\"payment\",\"data\":\"invalid\"}")]
    [InlineData("{\"type\":\"payment\",\"data\":{\"id\":[]}}")]
    public async Task MalformedNotification_ReturnsBadRequestInsteadOfServerError(string body)
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/api/v1/Payment/mercadopago/webhook", content);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UnsignedPaymentNotification_IsRejected()
    {
        using var factory = new CustomWebAppFactory();
        using var client = factory.CreateClient();
        using var content = new StringContent("{\"type\":\"payment\",\"data\":{\"id\":\"123\"}}", Encoding.UTF8, "application/json");
        (await client.PostAsync("/api/v1/Payment/mercadopago/webhook", content)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
