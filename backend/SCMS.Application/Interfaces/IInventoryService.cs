using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Inventory;

namespace SCMS.Application.Interfaces;

public interface IInventoryService
{
    Task<PagedResult<InventoryTransactionDto>> GetTransactionsAsync(PagedQuery query, Guid? productId = null, Guid? businessId = null);
    Task AdjustAsync(StockAdjustmentRequest r, Guid userId, Guid? businessId = null);
    Task TransferAsync(StockTransferRequest r, Guid userId, Guid? businessId = null);
    Task<List<InventoryTransactionDto>> GetProductHistoryAsync(Guid productId, Guid? businessId = null);
}
