using SCMS.Application.DTOs.Branches;

namespace SCMS.Application.Interfaces;

public interface IBranchService
{
    Task<List<BranchDto>> GetAllAsync(string? search, string? region, bool? active, List<Guid>? allowedBranchIds = null, Guid? businessId = null);
    Task<List<Guid>> GetAllowedBranchIdsAsync(Guid userId, List<string> roles);
    Task<BranchDto?> GetByIdAsync(Guid id);
    Task<BranchDto> CreateAsync(UpsertBranchRequest r);
    Task<BranchDto> UpdateAsync(Guid id, UpsertBranchRequest r);
    Task SetStatusAsync(Guid id, bool isActive, bool force = false);
    Task SetMainAsync(Guid id);
    Task<List<BranchEmployeeDto>> GetEmployeesAsync(Guid branchId);
    Task AssignEmployeeAsync(Guid branchId, Guid userId);
    Task RemoveEmployeeAsync(Guid branchId, Guid userId);
}
