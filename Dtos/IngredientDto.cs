namespace ContosoPizza.Dtos;

public record IngredientDto(
    int Id,
    string Name,
    string Unit,
    decimal StockQuantity,
    decimal LowStockThreshold,
    string StockStatus);
