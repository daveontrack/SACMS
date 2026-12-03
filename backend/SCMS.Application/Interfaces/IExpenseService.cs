using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Expenses;
using SCMS.Domain.Enums;

namespace SCMS.Application.Interfaces;

public interface IExpenseService
{
    Task<PagedResult<ExpenseDto>> GetPagedAsync(PagedQuery query, Guid? businessId = null, ExpenseStatus? status = null, ExpenseCategory? category = null, Guid? branchId = null);
    Task<ExpenseDto?> GetByIdAsync(Guid id);
    Task<ExpenseDto> CreateAsync(CreateExpenseRequest r, Guid userId, Guid? businessId = null);
    Task<ExpenseDto> UpdateAsync(Guid id, UpdateExpenseRequest r);
    Task SubmitAsync(Guid id, Guid userId);
    Task ApproveAsync(Guid id, Guid userId);
    Task RejectAsync(Guid id, Guid userId, string? reason = null);
    Task PayAsync(Guid id, PayExpenseRequest r, Guid userId);
    Task CancelAsync(Guid id, Guid userId);
    Task SetReceiptUrlAsync(Guid id, string url);
    Task DeleteAsync(Guid id);
    // categories
    Task<List<ExpenseCategoryDto>> GetCategoriesAsync(Guid? businessId = null);
    Task<ExpenseCategoryDto> CreateCategoryAsync(CreateExpenseCategoryRequest r, Guid? businessId = null);
    Task UpdateCategoryAsync(Guid id, UpdateExpenseCategoryRequest r);
    Task DeleteCategoryAsync(Guid id);
    Task<object> GetStatisticsAsync(Guid? businessId, DateTime? from, DateTime? to, Guid? branchId);
}