using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SCMS.API.Controllers;
using SCMS.Infrastructure.Data;

namespace SCMS.Tests;

public class HealthEndpointTests
{
    private static AppDbContext CreateDb()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new AppDbContext(opts);
    }

    [Fact]
    public void Live_Returns_Healthy()
    {
        using var db = CreateDb();
        var controller = new HealthController(db);
        var result = controller.Live() as OkObjectResult;
        Assert.NotNull(result);
        Assert.Equal(200, result!.StatusCode);
    }

    [Fact]
    public async Task Ready_Returns_Healthy_When_Database_Reachable()
    {
        using var db = CreateDb();
        var controller = new HealthController(db);
        var result = await controller.Ready() as OkObjectResult;
        Assert.NotNull(result);
        Assert.Equal(200, result!.StatusCode);
    }

    [Fact]
    public async Task Ready_Does_Not_Expose_Internals_On_Response()
    {
        using var db = CreateDb();
        var controller = new HealthController(db);
        var result = await controller.Ready() as OkObjectResult;
        var json = System.Text.Json.JsonSerializer.Serialize(result!.Value);
        Assert.DoesNotContain("Password", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ConnectionString", json, StringComparison.OrdinalIgnoreCase);
    }
}