namespace Shop.Api.Dtos;

public record CustomerListItemDto(int Id, string FullName, string? Email, int OrdersCount);
