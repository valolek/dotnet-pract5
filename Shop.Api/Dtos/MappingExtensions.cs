using Shop.DAL.Entities;

namespace Shop.Api.Dtos;

public static class MappingExtensions
{
    public static CategoryDto ToDto(this Category category) =>
        new(category.Id, category.Name, category.Description);

    public static ProductDto ToDto(this Product product) =>
        new(product.Id, product.CategoryId, product.Sku, product.Name,
            product.Description, product.Price, product.Stock, product.IsActive);
}
