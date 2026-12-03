using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Sales;

namespace SCMS.Application.Interfaces;

public interface ISaleService
{
    Task<PagedResult<SaleDto>> GetPagedAsync(PagedQuery query, Guid? customerId = null, Guid? businessId = null);
    Task<SaleDto?> GetByIdAsync(Guid id);
    Task<SaleDto> CheckoutAsync(CreateSaleRequest r, Guid salespersonId, Guid? businessId = null, bool discountAuthorized = false);
    Task<object> GetStatisticsAsync(Guid? businessId, DateTime? from, DateTime? to, Guid? branchId);
    Task CancelAsync(Guid id, Guid userId);
    Task<List<SaleDto>> GetByCustomerAsync(Guid customerId);
}
