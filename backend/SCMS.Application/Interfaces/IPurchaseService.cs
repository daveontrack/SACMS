using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Purchases;

namespace SCMS.Application.Interfaces;

public interface IPurchaseService
{
    Task<PagedResult<PurchaseDto>> GetPagedAsync(PagedQuery query, Guid? supplierId = null);
    Task<PurchaseDto?> GetByIdAsync(Guid id);
    Task<PurchaseDto> CreateAsync(CreatePurchaseRequest r, Guid userId, Guid? businessId = null);
    Task ApproveAsync(Guid id, Guid userId);
    Task<PurchaseDto> ReceiveAsync(ReceivePurchaseRequest r, Guid userId);
    Task CancelAsync(Guid id, Guid? userId = null);
}
