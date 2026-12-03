using SCMS.Domain.Enums;

namespace SCMS.Application.DTOs.Inventory;

public class InventoryTransactionDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string? ProductName { get; set; }
    public InventoryTransactionType Type { get; set; }
    public decimal Quantity { get; set; }
    public decimal BalanceAfter { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public DateTime TransactionDate { get; set; }
}

public class StockAdjustmentRequest
{
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; } // positive or negative
    public string? Notes { get; set; }
}

public class StockTransferRequest
{
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; }
    public Guid? FromBranchId { get; set; }
    public Guid? ToBranchId { get; set; }
    public string? Notes { get; set; }
}
