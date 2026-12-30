using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Dtos;
using Shop.Api.Services;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.Api.Controllers;

[ApiController]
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

    // GET /api/products
    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> GetAll(CancellationToken ct)
    {
        return await _db.Products
            .OrderBy(p => p.Name)
            .Select(p => p.ToDto())
            .ToListAsync(ct);
    }

    // GET /api/products/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> GetById(int id, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([id], ct);
        return product is null ? NotFound() : product.ToDto();
    }

    // GET /api/products/by-sku/PH-001
    [HttpGet("by-sku/{sku}")]
    public async Task<ActionResult<ProductDto>> GetBySku(string sku, CancellationToken ct)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Sku == sku, ct);
        return product is null ? NotFound() : product.ToDto();
    }

    // POST /api/products
    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create(SaveProductDto dto, CancellationToken ct)
    {
        // Граничний випадок: артикул уже зайнятий -> 409 замість 500
        var duplicate = await _db.Products.FirstOrDefaultAsync(p => p.Sku == dto.Sku, ct);
        if (duplicate is not null)
        {
            return SkuConflict(duplicate);
        }

        var product = new Product();
        Apply(product, dto);
        _db.Products.Add(product);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product.ToDto());
    }

    // PUT /api/products/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SaveProductDto dto, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([id], ct);
        if (product is null)
        {
            return NotFound();
        }

        // Сам товар, який змінюється, не враховується
        var duplicate = await _db.Products.FirstOrDefaultAsync(p => p.Sku == dto.Sku && p.Id != id, ct);
        if (duplicate is not null)
        {
            return SkuConflict(duplicate);
        }

        Apply(product, dto);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // DELETE /api/products/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([id], ct);
        if (product is null)
        {
            return NotFound();
        }

        _db.Products.Remove(product);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private ConflictObjectResult SkuConflict(Product other) =>
        Conflict($"Товар з артикулом {other.Sku} уже існує: «{other.Name}», {_formatter.Format(other.Price)}");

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
