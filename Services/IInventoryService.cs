using ContosoPizza.Dtos;

namespace ContosoPizza.Services;

public interface IInventoryService
{
    Task<IReadOnlyList<IngredientDto>> GetAllAsync(string? search, string? status, CancellationToken cancellationToken);
    Task<IngredientDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<IngredientDto> CreateAsync(CreateIngredientRequest request, CancellationToken cancellationToken);
    Task<IngredientDto?> UpdateDetailsAsync(int id, UpdateIngredientRequest request, CancellationToken cancellationToken);
    Task<IngredientDto?> SetStockAsync(int id, decimal newQuantity, CancellationToken cancellationToken);
    Task<StockAlertsDto> GetAlertsAsync(CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
    Task<StockValidationResult> ValidateStockForOrderAsync(
        IReadOnlyCollection<(int PizzaId, int Quantity)> items,
        CancellationToken cancellationToken);
    Task DeductStockAsync(
        IReadOnlyCollection<(int PizzaId, int Quantity)> items,
        CancellationToken cancellationToken);
}

public sealed record StockShortage(string IngredientName, decimal Required, decimal Available);

public sealed record StockValidationResult(bool IsValid, IReadOnlyList<StockShortage> Shortages);

public sealed class StockConcurrencyException(string message) : Exception(message);

public sealed class InventoryConflictException(string message) : Exception(message);
