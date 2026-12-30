using System.ComponentModel.DataAnnotations;

namespace Shop.Api.Dtos;

public record ProductDto(
    int Id, int CategoryId, string Sku, string Name, string? Description,
    decimal Price, int Stock, bool IsActive);

public record ProductListItemDto(
    int Id, string CategoryName, string Sku, string Name, decimal Price, int Stock);

public record ProductDetailsDto(
    int Id, int CategoryId, string CategoryName, string Sku, string Name, string? Description,
    decimal Price, int Stock, bool IsActive);

public class ProductQuery : PageQuery
{
    public int? CategoryId { get; set; }

    [StringLength(100)]
    public string? Search { get; set; }

    [RegularExpression("^(name|price)$", ErrorMessage = "sortBy: name або price")]
    public string? SortBy { get; set; }

    public bool Desc { get; set; }
}

public record SaveProductDto(
    [Range(1, int.MaxValue, ErrorMessage = "categoryId має бути додатним")] int CategoryId,
    [RegularExpression("^[A-Z0-9-]{3,20}$", ErrorMessage = "Артикул: 3-20 символів A-Z, 0-9 або дефіс")] string Sku,
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Назва має містити від 2 до 100 символів")] string Name,
    [StringLength(1000, ErrorMessage = "Опис має містити до 1000 символів")] string? Description,
    [Range(0.01, 1_000_000, ErrorMessage = "Ціна має бути більшою за 0 (не більше 1 000 000)")] decimal Price,
    [Range(0, int.MaxValue, ErrorMessage = "Залишок не може бути від'ємним")] int Stock,
    bool IsActive);
