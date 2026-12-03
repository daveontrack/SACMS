using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SCMS.Application.DTOs.Auth;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    public AuthController(IAuthService auth) { _auth = auth; }

    [EnableRateLimiting("login")]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest r)
    {
        try
        {
            var resp = await _auth.LoginAsync(r);
            SetRefreshCookie(resp.RefreshToken);
            return Ok(resp);
        }
        catch (UnauthorizedAccessException e) { return Unauthorized(new { message = e.Message }); }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await _auth.GetMeAsync(userId));
    }

    [Authorize(Roles = "SuperAdmin")]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest r)
    {
        try { return Ok(await _auth.RegisterAsync(r)); }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }

    [EnableRateLimiting("login")]
    [HttpPost("register-business")]
    public async Task<IActionResult> RegisterBusiness([FromBody] RegisterBusinessRequest r)
    {
        try
        {
            var resp = await _auth.RegisterBusinessAsync(r);
            SetRefreshCookie(resp.RefreshToken);
            return Ok(resp);
        }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest r)
    {
        var token = r.RefreshToken;
        if (string.IsNullOrWhiteSpace(token)) token = Request.Cookies["refresh_token"] ?? string.Empty;
        try
        {
            var resp = await _auth.RefreshAsync(token);
            SetRefreshCookie(resp.RefreshToken);
            return Ok(resp);
        }
        catch (UnauthorizedAccessException e) { return Unauthorized(new { message = e.Message }); }
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest r)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var token = r.RefreshToken;
        if (string.IsNullOrWhiteSpace(token)) token = Request.Cookies["refresh_token"] ?? string.Empty;
        await _auth.LogoutAsync(userId, token);
        Response.Cookies.Delete("refresh_token");
        return NoContent();
    }

    private void SetRefreshCookie(string token)
    {
        var secure = !HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
        Response.Cookies.Append("refresh_token", token, new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddDays(7),
            Path = "/api/v1/auth"
        });
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest r)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        try { await _auth.ChangePasswordAsync(userId, r); return NoContent(); }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest r)
    {
        await _auth.ForgotPasswordAsync(r);
        return Ok(new { message = "If the email exists, a reset link has been sent." });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest r)
    {
        try { await _auth.ResetPasswordAsync(r); return NoContent(); }
        catch (Exception e) { return BadRequest(new { message = e.Message }); }
    }
}
