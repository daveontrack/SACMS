using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Customers;

namespace SCMS.Application.Interfaces;

public interface ICustomerService
{
    Task<PagedResult<CustomerDto>> GetPagedAsync(PagedQuery query, string? type, string? region, bool? active, bool? hasBalance, List<Guid>? allowedBranchIds = null, Guid? businessId = null);
    Task<CustomerDto?> GetByIdAsync(Guid id);
    Task<CustomerDto> CreateAsync(CreateCustomerRequest request);
    Task<CustomerDto> UpdateAsync(Guid id, UpdateCustomerRequest request);
    Task DeleteAsync(Guid id);
    Task SetStatusAsync(Guid id, bool isActive);
    Task<List<CustomerDto>> SearchAsync(string term);
    Task<CustomerStatsDto> GetStatisticsAsync(List<Guid>? allowedBranchIds = null, Guid? businessId = null);
    Task<CustomerBalanceDto> GetBalanceAsync(Guid id);
    Task<CustomerTransactionsDto> GetTransactionsAsync(Guid id);
}
