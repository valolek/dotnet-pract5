using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Auth;
using Shop.Api.Dtos;
using Shop.Api.Errors;
using Shop.Api.Extensions;
using Shop.Api.Services;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.Api.Controllers;

[ApiController]
[Authorize(Policy = Policies.AdminOnly)]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly PriceFormatter _formatter;

    public ProductsController(AppDbContext db, PriceFormatter formatter)
    {
        _db = db;
        _formatter = formatter;
    }

    // GET /api/products?categoryId=2&search=телефон&sortBy=price&desc=true&page=2&pageSize=2
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ProductListItemDto>>> GetAll(
        [FromQuery] ProductQuery query, CancellationToken ct)
    {
        IQueryable<Product> products = _db.Products;

        if (query.CategoryId is not null)
        {
            products = products.Where(p => p.CategoryId == query.CategoryId);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            products = products.Where(p => p.Name.ToLower().Contains(search));
        }

        products = (query.SortBy, query.Desc) switch
        {
            ("price", false) => products.OrderBy(p => p.Price).ThenBy(p => p.Id),
            ("price", true) => products.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
            (_, true) => products.OrderByDescending(p => p.Name).ThenBy(p => p.Id),
            _ => products.OrderBy(p => p.Name).ThenBy(p => p.Id),
        };

        return await products
            .Select(p => new ProductListItemDto(p.Id, p.Category.Name, p.Sku, p.Name, p.Price, p.Stock))
            .ToPagedResultAsync(query, ct);
    }

    // GET /api/products/5
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDetailsDto>> GetById(int id, CancellationToken ct)
    {
        var product = await _db.Products
            .Where(p => p.Id == id)
            .Select(p => new ProductDetailsDto(
                p.Id, p.CategoryId, p.Category.Name, p.Sku, p.Name, p.Description,
                p.Price, p.Stock, p.IsActive))
            .FirstOrDefaultAsync(ct);

        return product ?? throw new NotFoundException("Товар", id);
    }

    // GET /api/products/by-sku/PH-001
    [HttpGet("by-sku/{sku}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> GetBySku(string sku, CancellationToken ct)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Sku == sku, ct)
            ?? throw new NotFoundException("Товар", sku);
        return product.ToDto();
    }

    // POST /api/products
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductDto>> Create(SaveProductDto dto, CancellationToken ct)
    {
        await EnsureCategoryExistsAsync(dto.CategoryId, ct);
        await EnsureSkuIsFreeAsync(dto.Sku, null, ct);

        var product = new Product();
        Apply(product, dto);
        _db.Products.Add(product);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product.ToDto());
    }

    // PUT /api/products/5
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, SaveProductDto dto, CancellationToken ct)
    {
        var product = await FindAsync(id, ct);
        await EnsureCategoryExistsAsync(dto.CategoryId, ct);
        await EnsureSkuIsFreeAsync(dto.Sku, id, ct);

        Apply(product, dto);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // DELETE /api/products/5
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var product = await FindAsync(id, ct);
        if (await _db.OrderItems.AnyAsync(i => i.ProductId == id, ct))
        {
            throw new ConflictException("Не можна видалити товар, який є в замовленнях");
        }

        _db.Products.Remove(product);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task<Product> FindAsync(int id, CancellationToken ct)
    {
        return await _db.Products.FindAsync([id], ct)
            ?? throw new NotFoundException("Товар", id);
    }

    private async Task EnsureCategoryExistsAsync(int categoryId, CancellationToken ct)
    {
        if (!await _db.Categories.AnyAsync(c => c.Id == categoryId, ct))
        {
            throw new NotFoundException("Категорія", categoryId);
        }
    }

    private async Task EnsureSkuIsFreeAsync(string sku, int? currentId, CancellationToken ct)
    {
        var other = await _db.Products.FirstOrDefaultAsync(p => p.Sku == sku && p.Id != currentId, ct);
        if (other is not null)
        {
            throw new ConflictException(
                $"Товар з артикулом {other.Sku} уже існує: «{other.Name}», {_formatter.Format(other.Price)}");
        }
    }

    private static void Apply(Product product, SaveProductDto dto)
    {
        product.CategoryId = dto.CategoryId;
        product.Sku = dto.Sku;
        product.Name = dto.Name;
        product.Description = dto.Description;
        product.Price = dto.Price;
        product.Stock = dto.Stock;
        product.IsActive = dto.IsActive;
    }
}
