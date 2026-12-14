using ContosoPizza.Models;

namespace ContosoPizza.Dtos;

public record InvoiceLineItemDto(string PizzaName, decimal UnitPrice, int Quantity, decimal Amount);

public record InvoiceDto(
    int? OrderId,
    string? Customer,
    IReadOnlyList<InvoiceLineItemDto> LineItems,
    decimal Subtotal,
    decimal Discount,
    string? DiscountLabel,
    decimal Tax,
    decimal Total,
    OrderStatus Status,
    DateTime CreatedAt);
