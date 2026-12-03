using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Users;
using SCMS.Application.Interfaces;
using SCMS.Infrastructure.Identity;
using SCMS.Infrastructure.Data;
using System.Linq;

namespace SCMS.Infrastructure.Services;

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IApplicationDbContext _db;
    public UserService(UserManager<ApplicationUser> userManager, IApplicationDbContext db) { _userManager = userManager; _db = db; }

    public async Task<PagedResult<UserDto>> GetPagedAsync(PagedQuery query)
    {
        var q = _userManager.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.ToLower();
            q = q.Where(u => u.FullName.ToLower().Contains(s) || (u.Email != null && u.Email.ToLower().Contains(s)));
        }
        var total = await q.CountAsync();
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var users = await q.OrderBy(u => u.FullName).Skip((page - 1) * size).Take(size).ToListAsync();

        // Load roles for the whole page in a single query. Calling GetRolesAsync per user
        // cost one round-trip each, which made this endpoint take ~10s for a 50-user page.
        var roleMap = new Dictionary<Guid, List<string>>();
        if (users.Count > 0)
        {
            var ctx = (AppDbContext)_db;
            var userIds = users.Select(u => u.Id).ToList();
            var userRoles = await (from ur in ctx.UserRoles
                                   join r in ctx.Roles on ur.RoleId equals r.Id
                                   where userIds.Contains(ur.UserId)
                                   select new { ur.UserId, Name = r.Name! }).ToListAsync();
            foreach (var ur in userRoles)
            {
                if (!roleMap.TryGetValue(ur.UserId, out var list)) roleMap[ur.UserId] = list = new List<string>();
                list.Add(ur.Name);
            }
        }

        var items = users.Select(u => new UserDto
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email ?? "",
            IsActive = u.IsActive,
            Roles = roleMap.TryGetValue(u.Id, out var roles) ? roles : new List<string>(),
            BusinessProfileId = u.BusinessProfileId,
            CreatedAt = u.CreatedAt
        }).ToList();
        return new PagedResult<UserDto> { Items = items, TotalCount = total, Page = page, PageSize = size };
    }

    public async Task<UserDto?> GetByIdAsync(Guid id)
    {
        var u = await _userManager.FindByIdAsync(id.ToString());
        if (u == null) return null;
        var roles = await _userManager.GetRolesAsync(u);
        return new UserDto { Id = u.Id, FullName = u.FullName, Email = u.Email ?? "", IsActive = u.IsActive, Roles = roles.ToList(), BusinessProfileId = u.BusinessProfileId, CreatedAt = u.CreatedAt };
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest r)
    {
        var existing = await _userManager.FindByEmailAsync(r.Email);
        if (existing != null) throw new InvalidOperationException("Email already in use");
        if (r.BusinessProfileId.HasValue)
        {
            var bp = await _db.BusinessProfiles.FindAsync(r.BusinessProfileId.Value);
            if (bp == null || !bp.IsActive) throw new InvalidOperationException("Invalid or inactive business profile");
        }
        var user = new ApplicationUser { UserName = r.Email, Email = r.Email, FullName = r.FullName, IsActive = r.IsActive, EmailConfirmed = true, BusinessProfileId = r.BusinessProfileId };
        var result = await _userManager.CreateAsync(user, r.Password);
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        if (!AllowedRoles.Contains(r.Role)) throw new InvalidOperationException("Invalid role");
        await _userManager.AddToRoleAsync(user, r.Role);
        return (await GetByIdAsync(user.Id))!;
    }

    public async Task<UserDto> UpdateAsync(Guid id, UpdateUserRequest r)
    {
        var user = await _userManager.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException();
        if (r.BusinessProfileId.HasValue)
        {
            var bp = await _db.BusinessProfiles.FindAsync(r.BusinessProfileId.Value);
            if (bp == null || !bp.IsActive) throw new InvalidOperationException("Invalid or inactive business profile");
        }
        user.FullName = r.FullName; user.IsActive = r.IsActive;
        user.BusinessProfileId = r.BusinessProfileId ?? user.BusinessProfileId;
        await _userManager.UpdateAsync(user);
        if (!string.IsNullOrWhiteSpace(r.Role))
        {
            if (!AllowedRoles.Contains(r.Role)) throw new InvalidOperationException("Invalid role");
            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Contains("SuperAdmin") && r.Role != "SuperAdmin")
            {
                var count = (await _userManager.GetUsersInRoleAsync("SuperAdmin")).Count(u => u.IsActive);
                if (count <= 1) throw new InvalidOperationException("Cannot remove the last active SuperAdmin");
            }
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, r.Role);
        }
        return (await GetByIdAsync(id))!;
    }

    public async Task DeleteAsync(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException();
        if (await _userManager.IsInRoleAsync(user, "SuperAdmin"))
        {
            var activeSuperAdmins = (await _userManager.GetUsersInRoleAsync("SuperAdmin")).Count(u => u.IsActive && u.Id != user.Id);
            if (activeSuperAdmins == 0) throw new InvalidOperationException("Cannot delete the last active SuperAdmin");
        }
        user.IsActive = false;
        await _userManager.UpdateAsync(user);
    }

    private static readonly string[] AllowedRoles = { "SuperAdmin", "BusinessOwner", "Manager", "SalesManager", "Salesperson", "Accountant" };

    public async Task AssignRoleAsync(Guid id, string role)
    {
        if (!AllowedRoles.Contains(role)) throw new InvalidOperationException("Invalid role");
        var user = await _userManager.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException();
        var currentRoles = await _userManager.GetRolesAsync(user);
        var wasSuperAdmin = currentRoles.Contains("SuperAdmin");
        if (wasSuperAdmin && role != "SuperAdmin")
        {
            var superAdminCount = (await _userManager.GetUsersInRoleAsync("SuperAdmin")).Count(u => u.IsActive);
            if (superAdminCount <= 1) throw new InvalidOperationException("Cannot remove the last active SuperAdmin");
        }
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        await _userManager.AddToRoleAsync(user, role);
    }

    public async Task SetStatusAsync(Guid id, bool isActive)
    {
        var user = await _userManager.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException();
        if (!isActive && await _userManager.IsInRoleAsync(user, "SuperAdmin"))
        {
            var activeSuperAdmins = (await _userManager.GetUsersInRoleAsync("SuperAdmin")).Count(u => u.IsActive && u.Id != user.Id);
            if (activeSuperAdmins == 0) throw new InvalidOperationException("Cannot deactivate the last active SuperAdmin");
        }
        user.IsActive = isActive;
        await _userManager.UpdateAsync(user);
    }
}
