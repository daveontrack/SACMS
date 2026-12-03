namespace SCMS.Application.DTOs.Dashboard;

public class DashboardSummaryDto
{
    public decimal TotalSales { get; set; }
    public decimal TodaySales { get; set; }
    public decimal WeeklySales { get; set; }
    public decimal MonthlySales { get; set; }
    public decimal AnnualSales { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal EstimatedGrossProfit { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalProducts { get; set; }
    public decimal OutstandingBalances { get; set; }
    public decimal TotalExpenses { get; set; }
    public int LowStockCount { get; set; }
    public int RecentSalesCount { get; set; }
}

public class ChartPoint { public string Label { get; set; } = string.Empty; public decimal Value { get; set; } }
public class MonthlySalesDto { public List<ChartPoint> Points { get; set; } = new(); }
public class CategorySalesDto { public string Category { get; set; } = string.Empty; public decimal Amount { get; set; } }
public class PaymentMethodDto { public string Method { get; set; } = string.Empty; public decimal Amount { get; set; } }
public class TopProductDto { public Guid ProductId { get; set; } public string Name { get; set; } = string.Empty; public decimal Quantity { get; set; } public decimal Revenue { get; set; } }
public class SalespersonPerfDto { public Guid UserId { get; set; } public string Name { get; set; } = string.Empty; public decimal TotalSales { get; set; } public int Count { get; set; } }
public class CustomerGrowthDto { public string Month { get; set; } = string.Empty; public int Count { get; set; } }
