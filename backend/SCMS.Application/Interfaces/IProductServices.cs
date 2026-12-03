using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Products;

namespace SCMS.Application.Interfaces;

public interface ICategoryService
{
    Task<List<CategoryDto>> GetAllAsync(Guid? businessId = null);
    Task<CategoryDto> CreateAsync(CreateCategoryRequest r);
    Task<CategoryDto> UpdateAsync(Guid id, UpdateCategoryRequest r);
    Task SetStatusAsync(Guid id, bool isActive);
    Task DeleteAsync(Guid id);
}

public interface IBrandService
{
    Task<List<BrandDto>> GetAllAsync(Guid? businessId = null);
    Task<BrandDto> CreateAsync(CreateBrandRequest r);
    Task<BrandDto> UpdateAsync(Guid id, UpdateBrandRequest r);
    Task SetStatusAsync(Guid id, bool isActive);
    Task DeleteAsync(Guid id);
}

public interface IProductService
{
    Task<PagedResult<ProductDto>> GetPagedAsync(PagedQuery query, Guid? categoryId = null, Guid? businessId = null);
    Task<ProductDto?> GetByIdAsync(Guid id);
    Task<ProductDto> CreateAsync(CreateProductRequest r);
    Task<ProductDto> UpdateAsync(Guid id, UpdateProductRequest r);
    Task SetStatusAsync(Guid id, bool isActive);
    Task DeleteAsync(Guid id);
    Task<List<ProductDto>> SearchAsync(string term, Guid? businessId = null);
    Task<List<ProductDto>> GetLowStockAsync(Guid? businessId = null);
    Task<ProductStatsDto> GetStatisticsAsync(Guid? businessId = null);
}
