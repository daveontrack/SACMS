using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SCMS.Application.DTOs.Auth;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;
using SCMS.Application.Interfaces;
using SCMS.Infrastructure.Identity;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace SCMS.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IApplicationDbContext _db;
    private readonly IConfiguration _config;
    private readonly IEmailService _email;

    public AuthService(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IApplicationDbContext db, IConfiguration config, IEmailService email)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
        _config = config;
        _email = email;
    }

    private string JwtKey => _config["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key missing");
    private string JwtIssuer => _config["Jwt:Issuer"] ?? "SCMS";
    private string JwtAudience => _config["Jwt:Audience"] ?? "SCMS";

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null || !user.IsActive)
        {
            await WriteAuditAsync(null, "LoginFailed", request.Email);
            throw new UnauthorizedAccessException("Invalid credentials");
        }
        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            await WriteAuditAsync(user.Id, "LoginFailed", request.Email);
            throw new UnauthorizedAccessException("Invalid credentials");
        }
        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);
        await WriteAuditAsync(user.Id, "LoginSuccess", request.Email);
        return await GenerateAuthResponse(user);
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing != null) throw new InvalidOperationException("Email already in use");
        var user = new ApplicationUser { UserName = request.Email, Email = request.Email, FullName = request.FullName, EmailConfirmed = true };
        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        var role = string.IsNullOrWhiteSpace(request.Role) ? "Salesperson" : request.Role;
        await _userManager.AddToRoleAsync(user, role);
        return await GenerateAuthResponse(user);
    }

    public async Task<AuthResponse> RegisterBusinessAsync(RegisterBusinessRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.BusinessName)) throw new InvalidOperationException("Business name is required");
        if (string.IsNullOrWhiteSpace(request.FullName)) throw new InvalidOperationException("Full name is required");
        if (string.IsNullOrWhiteSpace(request.Email)) throw new InvalidOperationException("Email is required");

        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing != null) throw new InvalidOperationException("Email already in use");

        var profile = new BusinessProfile
        {
            LegalName = request.BusinessName.Trim(),
            DisplayName = request.BusinessName.Trim(),
            Email = request.Email,
            Phone = request.Phone,
            Region = request.Region,
            Address = request.Address,
            IsActive = true,
            // Newly self-registered businesses start pending and are blocked until
            // an administrator approves them. The client cannot influence this.
            Status = BusinessStatus.Pending
        };
        _db.BusinessProfiles.Add(profile);
        await _db.SaveChangesAsync();

        // Role is fixed server-side; the client cannot choose a role here.
        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName,
            EmailConfirmed = true,
            BusinessProfileId = profile.Id
        };
        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            _db.BusinessProfiles.Remove(profile);
            await _db.SaveChangesAsync();
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        }
        await _userManager.AddToRoleAsync(user, "BusinessOwner");

        _db.Branches.Add(new Branch
        {
            BusinessProfileId = profile.Id,
            Name = request.BusinessName.Trim() + " Main",
            Code = "MAIN",
            Phone = request.Phone,
            Region = request.Region,
            Address = request.Address,
            IsMainBranch = true,
            IsActive = true,
            Status = BranchStatus.Active
        });

        // Seed a default chart of accounts so sales can post journals immediately.
        var defaults = new[]
        {
            ("1000", "Cash", AccountType.Asset),
            ("1100", "Bank", AccountType.Asset),
            ("1200", "Accounts Receivable", AccountType.Asset),
            ("1300", "Inventory", AccountType.Asset),
            ("2000", "Accounts Payable", AccountType.Liability),
            ("2100", "VAT Payable", AccountType.Liability),
            ("3000", "Owner Capital", AccountType.Equity),
            ("3100", "Retained Earnings", AccountType.Equity),
            ("4000", "Sales Revenue", AccountType.Revenue),
            ("5000", "Cost of Goods Sold", AccountType.Expense),
            ("5100", "Rent", AccountType.Expense),
            ("5200", "Salaries", AccountType.Expense),
            ("5300", "Utilities", AccountType.Expense),
        };
        foreach (var (code, name, type) in defaults)
            _db.Accounts.Add(new Account { BusinessProfileId = profile.Id, Code = code, Name = name, Type = type, IsActive = true });

        await _db.SaveChangesAsync();

        await WriteAuditAsync(user.Id, "BusinessRegistered", profile.Id.ToString());
        return await GenerateAuthResponse(user);
    }

    public async Task<AuthResponse> RefreshAsync(string refreshToken)
    {
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.Token == refreshToken);
        if (stored == null || !stored.IsActive) throw new UnauthorizedAccessException("Invalid refresh token");
        var user = await _userManager.FindByIdAsync(stored.UserId.ToString());
        if (user == null || !user.IsActive) throw new UnauthorizedAccessException("Invalid user");
        stored.RevokedAt = DateTime.UtcNow;
        var newToken = GenerateRefreshToken();
        stored.ReplacedByToken = newToken;
        _db.RefreshTokens.Add(new RefreshToken { UserId = user.Id, Token = newToken, ExpiresAt = DateTime.UtcNow.AddDays(7) });
        await _db.SaveChangesAsync();
        return await GenerateAuthResponse(user, newToken);
    }

    public async Task LogoutAsync(Guid userId, string refreshToken)
    {
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.Token == refreshToken && t.UserId == userId);
        if (stored != null) { stored.RevokedAt = DateTime.UtcNow; await _db.SaveChangesAsync(); }
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString()) ?? throw new KeyNotFoundException("User not found");
        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        user.MustChangePassword = false;
        await _userManager.UpdateAsync(user);
        // revoke all refresh tokens
        var tokens = await _db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null).ToListAsync();
        foreach (var t in tokens) t.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await WriteAuditAsync(userId, "PasswordChanged", user.Email);
    }

    public async Task<UserInfo> GetMeAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString()) ?? throw new KeyNotFoundException("User not found");
        var roles = await _userManager.GetRolesAsync(user);
        return new UserInfo { Id = user.Id, FullName = user.FullName, Email = user.Email ?? "", Roles = roles.ToList(), MustChangePassword = user.MustChangePassword };
    }

    private async Task WriteAuditAsync(Guid? userId, string action, string? detail)
    {
        try
        {
            _db.AuditLogs.Add(new AuditLog { UserId = userId, Action = action, Entity = "Auth", NewValues = detail, Timestamp = DateTime.UtcNow });
            await _db.SaveChangesAsync();
        }
        catch { /* never fail auth due to audit */ }
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null) return; // don't leak
        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var frontendUrl = Environment.GetEnvironmentVariable("FRONTEND_URL") ?? _config["FrontendUrl"] ?? "http://localhost:5173";
        var link = $"{frontendUrl}/reset-password?email={Uri.EscapeDataString(request.Email)}&token={Uri.EscapeDataString(token)}";
        var html = $"<p>Reset your SCMS password by clicking <a href=\"{link}\">here</a>. This link expires shortly.</p>";
        try { await _email.SendAsync(request.Email, "Reset your SCMS password", html); }
        catch { /* don't leak */ }
        await WriteAuditAsync(user.Id, "ForgotPasswordRequested", request.Email);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null) return; // don't leak existence
        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        user.MustChangePassword = false;
        await _userManager.UpdateAsync(user);
    }

    private async Task<AuthResponse> GenerateAuthResponse(ApplicationUser user, string? refreshToken = null)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email ?? ""),
        };
        foreach (var r in roles) claims.Add(new Claim(ClaimTypes.Role, r));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddHours(2);
        var token = new JwtSecurityToken(JwtIssuer, JwtAudience, claims, expires: expires, signingCredentials: creds);
        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

        string rt;
        if (refreshToken != null) rt = refreshToken;
        else
        {
            rt = GenerateRefreshToken();
            _db.RefreshTokens.Add(new RefreshToken { UserId = user.Id, Token = rt, ExpiresAt = DateTime.UtcNow.AddDays(7) });
            await _db.SaveChangesAsync();
        }

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = rt,
            ExpiresAt = expires,
            MustChangePassword = user.MustChangePassword,
            User = new UserInfo { Id = user.Id, FullName = user.FullName, Email = user.Email ?? "", Roles = roles.ToList(), MustChangePassword = user.MustChangePassword }
        };
    }

    private static string GenerateRefreshToken()
    {
        var bytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes);
    }
}
