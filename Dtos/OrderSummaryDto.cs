using ContosoPizza.Models;

namespace ContosoPizza.Dtos;

public record OrderSummaryDto(
    int Id,
    int? CustomerId,
    string? Customer,
    DateTime CreatedAt,
    OrderStatus Status,
    decimal Total,
    int ItemCount);
