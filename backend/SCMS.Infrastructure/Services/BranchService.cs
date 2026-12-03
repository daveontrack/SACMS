using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs.Branches;
using SCMS.Application.Interfaces;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;
using SCMS.Infrastructure.Identity;

namespace SCMS.Infrastructure.Services;

public class BranchService : IBranchService
{
    private readonly IApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    public BranchService(IApplicationDbContext db, UserManager<ApplicationUser> users) { _db = db; _users = users; }

    private static BranchDto Map(Branch b) => new()
    {
        Id = b.Id,
        BusinessProfileId = b.BusinessProfileId,
        Name = b.Name,
        Code = b.Code,
        Description = b.Description,
        Phone = b.Phone,
        AlternativePhone = b.AlternativePhone,
        Email = b.Email,
        Region = b.Region,
        Zone = b.Zone,
        Woreda = b.Woreda,
        Kebele = b.Kebele,
        StreetAddress = b.StreetAddress,
        Address = b.Address,
        IsMainBranch = b.IsMainBranch,
        IsActive = b.IsActive,
        CreatedAt = b.CreatedAt,
    };

    public async Task<List<Guid>> GetAllowedBranchIdsAsync(Guid userId, List<string> roles)
    {
        return await _db.BranchUsers.Where(bu => bu.UserId == userId).Select(bu => bu.BranchId).ToListAsync();
    }

    public async Task<List<BranchDto>> GetAllAsync(string? search, string? region, bool? active, List<Guid>? allowedBranchIds = null, Guid? businessId = null)
    {
        var q = _db.Branches.AsQueryable();
        if (businessId.HasValue) q = q.Where(b => b.BusinessProfileId == businessId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            q = q.Where(b => b.Name.ToLower().Contains(s) || (b.Code != null && b.Code.ToLower().Contains(s)));
        }
        if (!string.IsNullOrWhiteSpace(region)) q = q.Where(b => b.Region == region);
        if (active.HasValue) q = q.Where(b => b.IsActive == active.Value);
        if (allowedBranchIds != null && allowedBranchIds.Count > 0) q = q.Where(b => allowedBranchIds.Contains(b.Id));
        return await q.OrderBy(b => b.Name).Select(b => Map(b)).ToListAsync();
    }

    public async Task<BranchDto?> GetByIdAsync(Guid id)
    {
        var b = await _db.Branches.FindAsync(id);
        return b == null ? null : Map(b);
    }

    public async Task<BranchDto> CreateAsync(UpsertBranchRequest r)
    {
        if (r.BusinessProfileId.HasValue)
        {
            var exists = await _db.BusinessProfiles.AnyAsync(x => x.Id == r.BusinessProfileId.Value);
            if (!exists) throw new InvalidOperationException("Business profile not found");
        }
        // duplicate code check
        if (!string.IsNullOrWhiteSpace(r.Code))
        {
            var dup = await _db.Branches.AnyAsync(b => b.Code == r.Code && b.BusinessProfileId == r.BusinessProfileId);
            if (dup) throw new InvalidOperationException("Branch code already exists");
        }
        var branch = new Branch
        {
            BusinessProfileId = r.BusinessProfileId,
            Name = r.Name,
            Code = r.Code,
            Description = r.Description,
            Phone = r.Phone,
            AlternativePhone = r.AlternativePhone,
            Email = r.Email,
            Region = r.Region,
            Zone = r.Zone,
            Woreda = r.Woreda,
            Kebele = r.Kebele,
            StreetAddress = r.StreetAddress,
            Address = r.Address,
            IsMainBranch = r.IsMainBranch,
            IsActive = true,
            Status = BranchStatus.Active,
        };
        if (r.IsMainBranch)
        {
            var others = await _db.Branches.Where(b => b.BusinessProfileId == r.BusinessProfileId && b.IsMainBranch).ToListAsync();
            foreach (var o in others) o.IsMainBranch = false;
        }
        _db.Branches.Add(branch);
        await _db.SaveChangesAsync();
        return Map(branch);
    }

    public async Task<BranchDto> UpdateAsync(Guid id, UpsertBranchRequest r)
    {
        var branch = await _db.Branches.FindAsync(id) ?? throw new KeyNotFoundException();
        if (!string.IsNullOrWhiteSpace(r.Code) && r.Code != branch.Code)
        {
            var dup = await _db.Branches.AnyAsync(b => b.Id != id && b.Code == r.Code && b.BusinessProfileId == branch.BusinessProfileId);
            if (dup) throw new InvalidOperationException("Branch code already exists");
        }
        branch.BusinessProfileId = r.BusinessProfileId ?? branch.BusinessProfileId;
        branch.Name = r.Name;
        branch.Code = r.Code;
        branch.Description = r.Description;
        branch.Phone = r.Phone;
        branch.AlternativePhone = r.AlternativePhone;
        branch.Email = r.Email;
        branch.Region = r.Region;
        branch.Zone = r.Zone;
        branch.Woreda = r.Woreda;
        branch.Kebele = r.Kebele;
        branch.StreetAddress = r.StreetAddress;
        branch.Address = r.Address;
        // main branch switch
        if (r.IsMainBranch && !branch.IsMainBranch)
        {
            var others = await _db.Branches.Where(b => b.Id != id && b.BusinessProfileId == branch.BusinessProfileId && b.IsMainBranch).ToListAsync();
            foreach (var o in others) o.IsMainBranch = false;
            branch.IsMainBranch = true;
        }
        else if (!r.IsMainBranch)
        {
            branch.IsMainBranch = false;
        }
        branch.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Map(branch);
    }

    public async Task SetStatusAsync(Guid id, bool isActive, bool force = false)
    {
        var branch = await _db.Branches.FindAsync(id) ?? throw new KeyNotFoundException();
        if (!isActive && branch.IsMainBranch)
        {
            var otherActiveMain = await _db.Branches.AnyAsync(b => b.Id != id && b.BusinessProfileId == branch.BusinessProfileId && b.IsMainBranch && b.IsActive);
            if (!otherActiveMain) throw new InvalidOperationException("Cannot deactivate the only active main branch");
        }
        if (!isActive && !force)
        {
            var hasOps = await _db.Sales.AnyAsync(s => s.BranchId == id) ||
                         await _db.Purchases.AnyAsync(p => p.BranchId == id) ||
                         await _db.InventoryTransactions.AnyAsync(t => t.BranchId == id);
            if (hasOps) throw new InvalidOperationException("Branch has operational records; deactivation requires force");
        }
        branch.IsActive = isActive;
        branch.Status = isActive ? BranchStatus.Active : BranchStatus.Inactive;
        branch.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task SetMainAsync(Guid id)
    {
        var branch = await _db.Branches.FindAsync(id) ?? throw new KeyNotFoundException();
        if (!branch.IsActive) throw new InvalidOperationException("Cannot set inactive branch as main");
        var others = await _db.Branches.Where(b => b.Id != id && b.BusinessProfileId == branch.BusinessProfileId && b.IsMainBranch).ToListAsync();
        foreach (var o in others) o.IsMainBranch = false;
        branch.IsMainBranch = true;
        branch.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<List<BranchEmployeeDto>> GetEmployeesAsync(Guid branchId)
    {
        var ids = await _db.BranchUsers.Where(bu => bu.BranchId == branchId).Select(bu => bu.UserId).ToListAsync();
        var result = new List<BranchEmployeeDto>();
        foreach (var uid in ids)
        {
            var u = await _users.FindByIdAsync(uid.ToString());
            if (u == null) continue;
            var roles = await _users.GetRolesAsync(u);
            result.Add(new BranchEmployeeDto { UserId = u.Id, FullName = u.FullName, Email = u.Email ?? "", Roles = roles.ToList() });
        }
        return result;
    }

    public async Task AssignEmployeeAsync(Guid branchId, Guid userId)
    {
        var branch = await _db.Branches.FindAsync(branchId) ?? throw new KeyNotFoundException("Branch not found");
        var user = await _users.FindByIdAsync(userId.ToString()) ?? throw new KeyNotFoundException("User not found");
        var exists = await _db.BranchUsers.AnyAsync(bu => bu.BranchId == branchId && bu.UserId == userId);
        if (exists) return;
        _db.BranchUsers.Add(new BranchUser { BranchId = branchId, UserId = userId });
        await _db.SaveChangesAsync();
    }

    public async Task RemoveEmployeeAsync(Guid branchId, Guid userId)
    {
        var bu = await _db.BranchUsers.FirstOrDefaultAsync(x => x.BranchId == branchId && x.UserId == userId);
        if (bu != null) { _db.BranchUsers.Remove(bu); await _db.SaveChangesAsync(); }
    }
}
