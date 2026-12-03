using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SCMS.Tests.Integration;

public class CustomerAuthorizationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    public CustomerAuthorizationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Theory]
    [InlineData("/api/v1/customers")]
    [InlineData("/api/v1/customers/statistics")]
    public async Task Get_Unauthenticated_Returns401(string url)
    {
        var res = await _client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Post_Unauthenticated_Returns401()
    {
        var res = await _client.PostAsync("/api/v1/customers", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Put_Unauthenticated_Returns401()
    {
        var res = await _client.PutAsync($"/api/v1/customers/{Guid.NewGuid()}", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Patch_Status_Unauthenticated_Returns401()
    {
        var res = await _client.PatchAsync($"/api/v1/customers/{Guid.NewGuid()}/status?isActive=false", null);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Delete_Unauthenticated_Returns401()
    {
        var res = await _client.DeleteAsync($"/api/v1/customers/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Balance_Unauthenticated_Returns401()
    {
        var res = await _client.GetAsync($"/api/v1/customers/{Guid.NewGuid()}/balance");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Transactions_Unauthenticated_Returns401()
    {
        var res = await _client.GetAsync($"/api/v1/customers/{Guid.NewGuid()}/transactions");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }
}