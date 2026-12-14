namespace ContosoPizza.Dtos;

public record CustomerDto(
    int Id,
    string Name,
    string Phone,
    string Email,
    IReadOnlyList<OrderSummaryDto> Orders);
