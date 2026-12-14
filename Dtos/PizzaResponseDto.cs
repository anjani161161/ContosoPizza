namespace ContosoPizza.Dtos;

public record PizzaResponseDto(
    int Id,
    string? Name,
    string? Description,
    string? Category,
    string? Size,
    decimal Price,
    bool IsAvailable,
    bool IsLocal,
    bool IsGlutenFree);
