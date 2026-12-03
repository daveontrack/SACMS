using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SCMS.Domain.Enums;
using SCMS.Infrastructure.Data;
using System.Security.Claims;
using System.Text.Json;

namespace SCMS.API.Middleware;

public class PendingBusinessMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<PendingBusinessMiddleware> _logger;

    public PendingBusinessMiddleware(RequestDelegate next, ILogger<PendingBusinessMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Only enforce for authenticated calls to the API surface.
        var isAuthenticated = context.User?.Identity?.IsAuthenticated ?? false;
        if (!isAuthenticated
            || !context.Request.Path.StartsWithSegments("/api/v1"))
        {
            await _next(context);
            return;
        }

        // Auth and health endpoints must remain reachable while a business is pending.
        if (context.Request.Path.StartsWithSegments("/api/v1/auth")
            || context.Request.Path.StartsWithSegments("/api/v1/health"))
        {
            await _next(context);
            return;
        }

        var path = context.Request.Path.Value ?? string.Empty;

        var userIdClaim = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            await _next(context);
            return;
        }

        // SuperAdmin and users without a business profile are not subject to business approval.
        using var scope = context.RequestServices.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var user = await db.Users
            .Include(u => u.BusinessProfile)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user != null
            && user.BusinessProfile != null
            && user.BusinessProfile.Status == BusinessStatus.Pending)
        {
            _logger.LogWarning("Blocked request from pending business user {UserId} (business {BusinessId}) to {Path}",
                userId, user.BusinessProfile.Id, path);

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json";
            var payload = new
            {
                success = false,
                message = "Your business registration is pending approval. Access will be enabled once an administrator approves your business.",
                code = "BUSINESS_PENDING_APPROVAL"
            };
            await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
            return;
        }

        await _next(context);
    }
}
