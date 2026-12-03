using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Suppliers;

namespace SCMS.Application.Interfaces;

public interface ISupplierService
{
    Task<PagedResult<SupplierDto>> GetPagedAsync(PagedQuery query, string? type, string? region, bool? active, bool? hasBalance, List<Guid>? allowedBranchIds = null, Guid? businessId = null);
    Task<SupplierDto?> GetByIdAsync(Guid id);
    Task<SupplierDto> CreateAsync(CreateSupplierRequest r);
    Task<SupplierDto> UpdateAsync(Guid id, UpdateSupplierRequest r);
    Task DeleteAsync(Guid id);
    Task SetStatusAsync(Guid id, bool isActive);
    Task<List<SupplierDto>> SearchAsync(string term);
    Task<SupplierStatsDto> GetStatisticsAsync(List<Guid>? allowedBranchIds = null, Guid? businessId = null);
    Task<SupplierBalanceDto> GetBalanceAsync(Guid id);
    Task<SupplierTransactionsDto> GetTransactionsAsync(Guid id);
    Task<List<SupplierTransactionDto>> GetPurchasesAsync(Guid id);
    Task<List<SupplierTransactionDto>> GetPaymentsAsync(Guid id);
}
