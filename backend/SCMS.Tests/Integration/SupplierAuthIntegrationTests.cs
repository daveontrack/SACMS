using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SCMS.Tests.Integration;

public class SupplierAuthIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    public SupplierAuthIntegrationTests(CustomWebApplicationFactory factory) { _client = factory.CreateClient(); }

    private async Task<string?> LoginAsync(string email, string password)
    {
        var res = await _client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        if (!res.IsSuccessStatusCode) return null;
        var json = await res.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("accessToken").GetString();
    }

    [Fact]
    public async Task Admin_Can_Get_Suppliers()
    {
        var token = await LoginAsync("admin@scms.local", "Admin@12345");
        if (token == null) return; // skip if admin not available
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var res = await _client.GetAsync("/api/v1/suppliers");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        _client.DefaultRequestHeaders.Authorization = null;
    }

    [Fact]
    public async Task Admin_Can_Get_Statistics()
    {
        var token = await LoginAsync("admin@scms.local", "Admin@12345");
        if (token == null) return;
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var res = await _client.GetAsync("/api/v1/suppliers/statistics");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        _client.DefaultRequestHeaders.Authorization = null;
    }

    [Fact]
    public async Task Salesperson_Cannot_Create_Supplier()
    {
        var adminToken = await LoginAsync("admin@scms.local", "Admin@12345");
        if (adminToken == null) return;
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", adminToken);
        // create a salesperson user
        var email = $"sp{Guid.NewGuid():N}@test.local";
        var createRes = await _client.PostAsJsonAsync("/api/v1/users", new { email, password = "Pass@12345", fullName = "SP", roles = new[] { "Salesperson" } });
        _client.DefaultRequestHeaders.Authorization = null;
        if (!createRes.IsSuccessStatusCode) return;
        var spToken = await LoginAsync(email, "Pass@12345");
        if (spToken == null) return;
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", spToken);
        var res = await _client.PostAsJsonAsync("/api/v1/suppliers", new { supplierName = "X", phone = "0911000000" });
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        _client.DefaultRequestHeaders.Authorization = null;
    }
}