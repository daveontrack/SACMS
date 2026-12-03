using SCMS.Application.DTOs.Reports;

namespace SCMS.Application.Interfaces;

public interface IReportService
{
    Task<List<SalesReportRow>> SalesReportAsync(DateRangeQuery q, Guid? businessId = null);
    Task<List<CustomerReportRow>> CustomerReportAsync(DateRangeQuery q, Guid? businessId = null);
    Task<List<ProductReportRow>> ProductReportAsync(DateRangeQuery q, Guid? businessId = null);
    Task<List<InventoryReportRow>> InventoryReportAsync(Guid? businessId = null);
    Task<FinancialSummaryDto> FinancialSummaryAsync(DateRangeQuery q, Guid? businessId = null);
}
