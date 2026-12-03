using SCMS.Application.DTOs.Dashboard;

namespace SCMS.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(Guid? branchId = null, Guid? businessId = null);
    Task<List<ChartPoint>> GetMonthlySalesAsync(int year, Guid? businessId = null);
    Task<List<CategorySalesDto>> GetSalesByCategoryAsync(Guid? businessId = null);
    Task<List<PaymentMethodDto>> GetPaymentMethodDistributionAsync(Guid? businessId = null);
    Task<List<TopProductDto>> GetTopProductsAsync(int top = 5, Guid? businessId = null);
    Task<List<SalespersonPerfDto>> GetSalespersonPerformanceAsync(Guid? businessId = null);
    Task<List<CustomerGrowthDto>> GetCustomerGrowthAsync(int year, Guid? businessId = null);
}
