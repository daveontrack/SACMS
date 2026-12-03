using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Payments;

namespace SCMS.Application.Interfaces;

public interface IPaymentService
{
    Task<PagedResult<PaymentDto>> GetPagedAsync(PagedQuery query);
    Task<PaymentDto> CreateAsync(CreatePaymentRequest r, Guid userId);
    Task<List<PaymentDto>> GetByCustomerAsync(Guid customerId);
    Task<List<PaymentDto>> GetBySupplierAsync(Guid supplierId);
}
