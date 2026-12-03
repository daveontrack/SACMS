using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SCMS.Tests.Integration;

public class PaymentAuthorizationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    public PaymentAuthorizationTests(CustomWebApplicationFactory factory) { _client = factory.CreateClient(); }

    [Fact]
    public async Task CreatePayment_Unauthenticated_Returns401()
    {
        var res = await _client.PostAsync("/api/v1/payments", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task ListPayments_Unauthenticated_Returns401()
    {
        var res = await _client.GetAsync("/api/v1/payments");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }
}