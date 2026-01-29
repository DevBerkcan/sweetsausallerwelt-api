using System;

namespace Shop.Application.DTOs
{
    public record ProductDto(Guid Id, string Name, string Slug, decimal Price, string Currency, string? ImageUrl);
    
    public record CreateOrderDto(string CustomerEmail, List<CartItemDto> Items);
    public record CartItemDto(Guid ProductId, int Quantity);
    
    public record OrderDto(Guid Id, string Status, decimal TotalAmount);
}
