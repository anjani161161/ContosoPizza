using ContosoPizza.Data;
using ContosoPizza.Dtos;
using ContosoPizza.Models;
using Microsoft.EntityFrameworkCore;

namespace ContosoPizza.Services;

public sealed class InventoryService(ContosoPizzaContext context) : IInventoryService
{
    public async Task<IReadOnlyList<IngredientDto>> GetAllAsync(
        string? search,
        string? status,
        CancellationToken cancellationToken)
    {
        var normalizedStatus = NormalizeStatus(status);
        var query = context.Ingredients.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim();
            query = query.Where(ingredient => ingredient.Name.Contains(searchTerm));
        }

        var ingredients = await query.OrderBy(ingredient => ingredient.Name).ToListAsync(cancellationToken);
        var results = ingredients.Select(ToDto);

        return normalizedStatus is null
            ? results.ToList()
            : results.Where(ingredient => ingredient.StockStatus == normalizedStatus).ToList();
    }

    public async Task<IngredientDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var ingredient = await context.Ingredients
            .AsNoTracking()
            .SingleOrDefaultAsync(ingredient => ingredient.Id == id, cancellationToken);

        return ingredient is null ? null : ToDto(ingredient);
    }

    public async Task<IngredientDto> CreateAsync(CreateIngredientRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var unit = request.Unit.Trim();
        await EnsureUniqueNameAsync(name, null, cancellationToken);

        var ingredient = new Ingredient
        {
            Name = name,
            Unit = unit,
            StockQuantity = request.StockQuantity!.Value,
            LowStockThreshold = request.LowStockThreshold!.Value
        };

        context.Ingredients.Add(ingredient);
        await context.SaveChangesAsync(cancellationToken);
        return ToDto(ingredient);
    }

    public async Task<IngredientDto?> UpdateDetailsAsync(
        int id,
        UpdateIngredientRequest request,
        CancellationToken cancellationToken)
    {
        var ingredient = await context.Ingredients.SingleOrDefaultAsync(ingredient => ingredient.Id == id, cancellationToken);
        if (ingredient is null)
            return null;

        if (request.Name is not null)
        {
            var name = request.Name.Trim();
            await EnsureUniqueNameAsync(name, id, cancellationToken);
            ingredient.Name = name;
        }

        if (request.Unit is not null)
            ingredient.Unit = request.Unit.Trim();

        if (request.LowStockThreshold.HasValue)
            ingredient.LowStockThreshold = request.LowStockThreshold.Value;

        await context.SaveChangesAsync(cancellationToken);
        return ToDto(ingredient);
    }

    public async Task<IngredientDto?> SetStockAsync(int id, decimal newQuantity, CancellationToken cancellationToken)
    {
        if (newQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(newQuantity), "Stock quantity cannot be negative.");

        var ingredient = await context.Ingredients.SingleOrDefaultAsync(ingredient => ingredient.Id == id, cancellationToken);
        if (ingredient is null)
            return null;

        ingredient.StockQuantity = newQuantity;
        await context.SaveChangesAsync(cancellationToken);
        return ToDto(ingredient);
    }

    public async Task<StockAlertsDto> GetAlertsAsync(CancellationToken cancellationToken)
    {
        var ingredients = await context.Ingredients
            .AsNoTracking()
            .OrderBy(ingredient => ingredient.Name)
            .ToListAsync(cancellationToken);
        var outOfStock = ingredients
            .Where(ingredient => ingredient.StockQuantity == 0)
            .Select(ToDto)
            .ToList();
        var lowStock = ingredients
            .Where(ingredient => ingredient.StockQuantity > 0 && ingredient.StockQuantity <= ingredient.LowStockThreshold)
            .Select(ToDto)
            .ToList();

        return new StockAlertsDto(outOfStock, lowStock, outOfStock.Count, lowStock.Count);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var ingredient = await context.Ingredients.SingleOrDefaultAsync(ingredient => ingredient.Id == id, cancellationToken);
        if (ingredient is null)
            return false;

        if (await context.PizzaIngredients.AnyAsync(recipe => recipe.IngredientId == id, cancellationToken))
            throw new InventoryConflictException("This ingredient is used in a pizza recipe and cannot be deleted.");

        context.Ingredients.Remove(ingredient);
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<StockValidationResult> ValidateStockForOrderAsync(
        IReadOnlyCollection<(int PizzaId, int Quantity)> items,
        CancellationToken cancellationToken)
    {
        ValidateOrderItems(items);
        var requirements = await GetRequirementsAsync(items, tracked: false, cancellationToken);
        var shortages = requirements
            .Where(requirement => requirement.Ingredient.StockQuantity < requirement.Required)
            .Select(requirement => new StockShortage(
                requirement.Ingredient.Name,
                requirement.Required,
                requirement.Ingredient.StockQuantity))
            .ToList();

        return new StockValidationResult(shortages.Count == 0, shortages);
    }

    public async Task DeductStockAsync(
        IReadOnlyCollection<(int PizzaId, int Quantity)> items,
        CancellationToken cancellationToken)
    {
        ValidateOrderItems(items);
        var requirements = await GetRequirementsAsync(items, tracked: false, cancellationToken);
        var shortages = requirements
            .Where(requirement => requirement.Ingredient.StockQuantity < requirement.Required)
            .ToList();

        if (shortages.Count > 0)
        {
            var description = string.Join(", ", shortages.Select(shortage =>
                $"{shortage.Ingredient.Name}: required {shortage.Required}, available {shortage.Ingredient.StockQuantity}"));
            throw new InvalidOperationException($"Insufficient ingredient stock: {description}.");
        }

        foreach (var requirement in requirements)
        {
            var updatedRows = await context.Ingredients
                .Where(ingredient => ingredient.Id == requirement.Ingredient.Id &&
                    ingredient.StockQuantity >= requirement.Required)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        ingredient => ingredient.StockQuantity,
                        ingredient => ingredient.StockQuantity - requirement.Required),
                    cancellationToken);

            if (updatedRows != 1)
            {
                throw new StockConcurrencyException(
                    $"Stock for {requirement.Ingredient.Name} changed while the order was being confirmed.");
            }
        }

        // Updates participate in the caller's transaction; the caller owns transaction and commit/rollback.
    }

    private async Task EnsureUniqueNameAsync(string name, int? excludingId, CancellationToken cancellationToken)
    {
        var normalizedName = name.ToUpper();
        var duplicateExists = await context.Ingredients.AnyAsync(
            ingredient => ingredient.Name.ToUpper() == normalizedName && ingredient.Id != excludingId,
            cancellationToken);

        if (duplicateExists)
            throw new InventoryConflictException("An ingredient with this name already exists.");
    }

    private async Task<List<IngredientRequirement>> GetRequirementsAsync(
        IReadOnlyCollection<(int PizzaId, int Quantity)> items,
        bool tracked,
        CancellationToken cancellationToken)
    {
        var quantityByPizza = items
            .GroupBy(item => item.PizzaId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Quantity));
        var pizzaIds = quantityByPizza.Keys.ToArray();

        IQueryable<PizzaIngredient> recipeQuery = context.PizzaIngredients;
        IQueryable<Ingredient> ingredientQuery = context.Ingredients;
        if (!tracked)
        {
            recipeQuery = recipeQuery.AsNoTracking();
            ingredientQuery = ingredientQuery.AsNoTracking();
        }

        var recipes = await recipeQuery
            .Where(recipe => pizzaIds.Contains(recipe.PizzaId))
            .ToListAsync(cancellationToken);
        var requiredByIngredient = recipes
            .GroupBy(recipe => recipe.IngredientId)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(recipe => recipe.QuantityRequired * quantityByPizza[recipe.PizzaId]));
        var ingredients = await ingredientQuery
            .Where(ingredient => requiredByIngredient.Keys.Contains(ingredient.Id))
            .ToDictionaryAsync(ingredient => ingredient.Id, cancellationToken);

        return requiredByIngredient
            .Where(requirement => ingredients.ContainsKey(requirement.Key))
            .Select(requirement => new IngredientRequirement(ingredients[requirement.Key], requirement.Value))
            .ToList();
    }

    private static void ValidateOrderItems(IReadOnlyCollection<(int PizzaId, int Quantity)> items)
    {
        if (items.Count == 0)
            throw new ArgumentException("At least one order item is required.", nameof(items));
        if (items.Any(item => item.PizzaId <= 0 || item.Quantity <= 0))
            throw new ArgumentOutOfRangeException(nameof(items), "Pizza IDs and quantities must be positive.");
    }

    private static string? NormalizeStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
            return null;

        return status.Trim().ToLowerInvariant() switch
        {
            "instock" => "InStock",
            "lowstock" => "LowStock",
            "outofstock" => "OutOfStock",
            _ => throw new ArgumentException("Status must be InStock, LowStock, or OutOfStock.", nameof(status))
        };
    }

    private static IngredientDto ToDto(Ingredient ingredient)
    {
        var status = ingredient.StockQuantity == 0
            ? "OutOfStock"
            : ingredient.StockQuantity <= ingredient.LowStockThreshold
                ? "LowStock"
                : "InStock";

        return new IngredientDto(
            ingredient.Id,
            ingredient.Name,
            ingredient.Unit,
            ingredient.StockQuantity,
            ingredient.LowStockThreshold,
            status);
    }

    private sealed record IngredientRequirement(Ingredient Ingredient, decimal Required);
}
