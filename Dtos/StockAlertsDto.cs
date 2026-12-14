namespace ContosoPizza.Dtos;

public record StockAlertsDto(
    IReadOnlyList<IngredientDto> OutOfStock,
    IReadOnlyList<IngredientDto> LowStock,
    int OutOfStockCount,
    int LowStockCount);
