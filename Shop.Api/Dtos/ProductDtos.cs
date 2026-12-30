namespace Shop.Api.Dtos;

public record ProductDto(
    int Id, int CategoryId, string Sku, string Name, string? Description,
    decimal Price, int Stock, bool IsActive);

public record SaveProductDto(
    int CategoryId, string Sku, string Name, string? Description,
    decimal Price, int Stock, bool IsActive);
