namespace Shop.Api.Dtos;

public record CategoryDto(int Id, string Name, string? Description);

public record SaveCategoryDto(string Name, string? Description);
