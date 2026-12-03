using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SCMS.Application.DTOs.Common;
using SCMS.Application.DTOs.Products;
using SCMS.Application.Interfaces;
using SCMS.Domain.Enums;
using SCMS.Infrastructure.Identity;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly IProductService _products;
    private readonly ICategoryService _categories;
    private readonly IBrandService _brands;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IWebHostEnvironment _env;
    public ProductsController(IProductService products, ICategoryService categories, IBrandService brands, UserManager<ApplicationUser> users, IWebHostEnvironment env)
    { _products = products; _categories = categories; _brands = brands; _users = users; _env = env; }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private List<string> CurrentRoles => User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
    private async Task<Guid?> CurrentBusinessIdAsync()
    {
        if (CurrentRoles.Contains("SuperAdmin")) return null;
        var u = await _users.FindByIdAsync(CurrentUserId.ToString());
        return u?.BusinessProfileId;
    }
    // Categories
    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories() => Ok(await _categories.GetAllAsync(await CurrentBusinessIdAsync()));
    [HttpPost("categories")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> CreateCategory([FromBody] CreateCategoryRequest r)
    {
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue) r.BusinessProfileId = bid.Value;
        return Ok(await _categories.CreateAsync(r));
    }
    [HttpPut("categories/{id:guid}")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> UpdateCategory(Guid id, [FromBody] UpdateCategoryRequest r)
    {
        var all = await _categories.GetAllAsync(await CurrentBusinessIdAsync());
        if (!all.Any(c => c.Id == id)) return Forbid();
        return Ok(await _categories.UpdateAsync(id, r));
    }
    [HttpPatch("categories/{id:guid}/status")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> SetCategoryStatus(Guid id, [FromQuery] bool isActive)
    {
        var all = await _categories.GetAllAsync(await CurrentBusinessIdAsync());
        if (!all.Any(c => c.Id == id)) return Forbid();
        await _categories.SetStatusAsync(id, isActive); return NoContent();
    }
    [HttpDelete("categories/{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Manager")]
    public async Task<IActionResult> DeleteCategory(Guid id) { await _categories.DeleteAsync(id); return NoContent(); }

    // Brands
    [HttpGet("brands")]
    public async Task<IActionResult> GetBrands() => Ok(await _brands.GetAllAsync(await CurrentBusinessIdAsync()));
    [HttpPost("brands")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> CreateBrand([FromBody] CreateBrandRequest r)
    {
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue) r.BusinessProfileId = bid.Value;
        return Ok(await _brands.CreateAsync(r));
    }
    [HttpPut("brands/{id:guid}")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> UpdateBrand(Guid id, [FromBody] UpdateBrandRequest r)
    {
        var all = await _brands.GetAllAsync(await CurrentBusinessIdAsync());
        if (!all.Any(b => b.Id == id)) return Forbid();
        return Ok(await _brands.UpdateAsync(id, r));
    }
    [HttpPatch("brands/{id:guid}/status")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> SetBrandStatus(Guid id, [FromQuery] bool isActive)
    {
        var all = await _brands.GetAllAsync(await CurrentBusinessIdAsync());
        if (!all.Any(b => b.Id == id)) return Forbid();
        await _brands.SetStatusAsync(id, isActive); return NoContent();
    }
    [HttpDelete("brands/{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Manager")]
    public async Task<IActionResult> DeleteBrand(Guid id) { await _brands.DeleteAsync(id); return NoContent(); }

    // Products
    [HttpGet("products")]
    public async Task<IActionResult> GetProducts([FromQuery] PagedQuery q, [FromQuery] Guid? categoryId) => Ok(await _products.GetPagedAsync(q, categoryId, await CurrentBusinessIdAsync()));
    [HttpGet("products/{id:guid}")]
    public async Task<IActionResult> GetProduct(Guid id)
    {
        var r = await _products.GetByIdAsync(id);
        if (r == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue && r.BusinessProfileId != bid.Value) return Forbid();
        return Ok(r);
    }
    [HttpGet("products/search")]
    public async Task<IActionResult> SearchProducts([FromQuery] string term) => Ok(await _products.SearchAsync(term, await CurrentBusinessIdAsync()));
    [HttpGet("products/low-stock")]
    public async Task<IActionResult> LowStock() => Ok(await _products.GetLowStockAsync(await CurrentBusinessIdAsync()));
    [HttpPost("products")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductRequest r)
    {
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue) r.BusinessProfileId = bid.Value;
        return Ok(await _products.CreateAsync(r));
    }
    [HttpPut("products/{id:guid}")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> UpdateProduct(Guid id, [FromBody] UpdateProductRequest r)
    {
        var existing = await _products.GetByIdAsync(id);
        if (existing == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue && existing.BusinessProfileId != bid.Value) return Forbid();
        if (bid.HasValue) r.BusinessProfileId = bid.Value;
        return Ok(await _products.UpdateAsync(id, r));
    }
    [HttpDelete("products/{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Manager")]
    public async Task<IActionResult> DeleteProduct(Guid id)
    {
        var existing = await _products.GetByIdAsync(id);
        if (existing == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue && existing.BusinessProfileId != bid.Value) return Forbid();
        await _products.DeleteAsync(id); return NoContent();
    }

    [HttpPatch("products/{id:guid}/status")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> SetProductStatus(Guid id, [FromQuery] bool isActive)
    {
        var existing = await _products.GetByIdAsync(id);
        if (existing == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue && existing.BusinessProfileId != bid.Value) return Forbid();
        await _products.SetStatusAsync(id, isActive); return NoContent();
    }

    [HttpGet("products/statistics")]
    public async Task<IActionResult> ProductStatistics() => Ok(await _products.GetStatisticsAsync(await CurrentBusinessIdAsync()));

    [HttpPost("products/{id:guid}/image")]
    [Authorize(Roles = "SuperAdmin,BusinessOwner,Manager")]
    public async Task<IActionResult> UploadImage(Guid id, IFormFile file)
    {
        var existing = await _products.GetByIdAsync(id);
        if (existing == null) return NotFound();
        var bid = await CurrentBusinessIdAsync();
        if (bid.HasValue && existing.BusinessProfileId != bid.Value) return Forbid();
        if (file == null || file.Length == 0) return BadRequest(new { message = "No file" });
        if (file.Length > 2 * 1024 * 1024) return BadRequest(new { message = "File too large (max 2MB)" });
        var allowed = new[] { ".png", ".jpg", ".jpeg", ".webp" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowed.Contains(ext)) return BadRequest(new { message = "Invalid format" });
        if (!file.ContentType.StartsWith("image/")) return BadRequest(new { message = "Invalid content type" });
        var dir = Path.Combine(_env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"), "uploads", "products");
        Directory.CreateDirectory(dir);
        var name = $"{Guid.NewGuid()}{ext}";
        var path = Path.Combine(dir, name);
        using (var stream = System.IO.File.Create(path)) { await file.CopyToAsync(stream); }
        var url = $"/uploads/products/{name}";
        var req = new UpdateProductRequest { Name = existing.Name, Sku = existing.Sku, Barcode = existing.Barcode, Description = existing.Description, CategoryId = existing.CategoryId, BrandId = existing.BrandId, PurchasePrice = existing.PurchasePrice, SellingPrice = existing.SellingPrice, Unit = Enum.Parse<UnitOfMeasure>(existing.Unit), IsTaxable = existing.IsTaxable, TaxRate = existing.TaxRate, MinStock = existing.MinStock, ImageUrl = url };
        await _products.UpdateAsync(id, req);
        return Ok(new { imageUrl = url });
    }
}
