using System.ComponentModel.DataAnnotations;

namespace Shop.Api.Dtos;

public record CategoryDto(int Id, string Name, string? Description);

public record SaveCategoryDto(
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Назва має містити від 2 до 100 символів")] string Name,
    [StringLength(500, ErrorMessage = "Опис має містити до 500 символів")] string? Description);
