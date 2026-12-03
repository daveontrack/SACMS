using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Returns;

namespace SCMS.Application.Interfaces;

public interface IReturnService
{
    Task<PagedResult<ReturnDto>> GetPagedAsync(PagedQuery query, Guid? businessId = null);
    Task<ReturnDto?> GetByIdAsync(Guid id);
    Task<ReturnDto> CreateAsync(CreateReturnRequest r, Guid userId, Guid? businessId = null);
    Task ApproveAsync(Guid id, Guid userId);
    Task RejectAsync(Guid id, Guid userId, string? notes = null);
    Task ReceiveAsync(Guid id, List<ReceiveReturnItem> items, Guid userId);
    Task RefundAsync(Guid id, CreateRefundRequest r, Guid userId);
    Task CancelAsync(Guid id, Guid userId);
    Task<ReturnEligibilityDto> GetEligibilityAsync(Guid saleId);
}