using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SCMS.Application.DTOs.Products;
using SCMS.Application.DTOs.Sales;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/v1/pos")]
[Authorize]
public class PosController : ControllerBase
{
    private readonly IProductService _products;
    private readonly ISaleService _sales;
    public PosController(IProductService products, ISaleService sales) { _products = products; _sales = sales; }

    [HttpGet("products")]
    public async Task<IActionResult> Products([FromQuery] string? search, [FromQuery] Guid? categoryId)
    {
        if (!string.IsNullOrWhiteSpace(search)) return Ok(await _products.SearchAsync(search));
        var q = new SCMS.Application.DTOs.Common.PagedQuery { PageSize = 100 };
        return Ok(await _products.GetPagedAsync(q, categoryId));
    }

    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout([FromBody] PosCheckoutRequest r)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await _sales.CheckoutAsync(r, userId));
    }
}
