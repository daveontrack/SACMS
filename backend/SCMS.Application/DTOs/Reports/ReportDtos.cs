namespace SCMS.Application.DTOs.Reports;

public class SalesReportRow { public string InvoiceNumber { get; set; } = string.Empty; public DateTime SaleDate { get; set; } public string? CustomerName { get; set; } public decimal TotalAmount { get; set; } public decimal PaidAmount { get; set; } public string Status { get; set; } = string.Empty; }
public class CustomerReportRow { public Guid CustomerId { get; set; } public string FullName { get; set; } = string.Empty; public string? Phone { get; set; } public decimal OutstandingBalance { get; set; } public decimal TotalPurchases { get; set; } public DateTime RegistrationDate { get; set; } }
public class ProductReportRow { public Guid ProductId { get; set; } public string Name { get; set; } = string.Empty; public string? Category { get; set; } public decimal StockQuantity { get; set; } public decimal SoldQuantity { get; set; } public decimal Revenue { get; set; } }
public class InventoryReportRow { public Guid ProductId { get; set; } public string Name { get; set; } = string.Empty; public decimal StockQuantity { get; set; } public decimal MinStock { get; set; } public decimal UnitPrice { get; set; } public decimal Value { get; set; } }
public class FinancialSummaryDto
{
    public decimal TotalRevenue { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal CostOfGoodsSold { get; set; }
    public decimal GrossProfit { get; set; }
    public decimal NetProfit { get; set; }
    public decimal TotalReceivables { get; set; }
    public decimal TotalPayables { get; set; }
    public decimal CashReceived { get; set; }
}
public class DateRangeQuery { public DateTime? From { get; set; } public DateTime? To { get; set; } }
