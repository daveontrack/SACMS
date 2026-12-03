using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Users;

namespace SCMS.Application.Interfaces;

public interface IUserService
{
    Task<PagedResult<UserDto>> GetPagedAsync(PagedQuery query);
    Task<UserDto?> GetByIdAsync(Guid id);
    Task<UserDto> CreateAsync(CreateUserRequest r);
    Task<UserDto> UpdateAsync(Guid id, UpdateUserRequest r);
    Task DeleteAsync(Guid id);
    Task AssignRoleAsync(Guid id, string role);
    Task SetStatusAsync(Guid id, bool isActive);
}
