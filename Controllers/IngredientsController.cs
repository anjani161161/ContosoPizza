using ContosoPizza.Dtos;
using ContosoPizza.Services;
using Microsoft.AspNetCore.Mvc;

namespace ContosoPizza.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class IngredientsController(IInventoryService inventoryService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IngredientDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(status) &&
            !new[] { "InStock", "LowStock", "OutOfStock" }.Contains(status.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            return Problem(
                title: "Invalid stock status",
                detail: "Status must be InStock, LowStock, or OutOfStock.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        return Ok(await inventoryService.GetAllAsync(search, status, cancellationToken));
    }

    [HttpGet("alerts")]
    public async Task<ActionResult<StockAlertsDto>> GetAlerts(CancellationToken cancellationToken) =>
        Ok(await inventoryService.GetAlertsAsync(cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<IngredientDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var ingredient = await inventoryService.GetByIdAsync(id, cancellationToken);
        return ingredient is null ? NotFound() : Ok(ingredient);
    }

    [HttpPost]
    public async Task<ActionResult<IngredientDto>> Create(
        CreateIngredientRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        try
        {
            var ingredient = await inventoryService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = ingredient.Id }, ingredient);
        }
        catch (InventoryConflictException exception)
        {
            return Problem(title: "Ingredient conflict", detail: exception.Message, statusCode: StatusCodes.Status409Conflict);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<IngredientDto>> UpdateDetails(
        int id,
        UpdateIngredientRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        try
        {
            var ingredient = await inventoryService.UpdateDetailsAsync(id, request, cancellationToken);
            return ingredient is null ? NotFound() : Ok(ingredient);
        }
        catch (InventoryConflictException exception)
        {
            return Problem(title: "Ingredient conflict", detail: exception.Message, statusCode: StatusCodes.Status409Conflict);
        }
    }

    [HttpPatch("{id:int}/stock")]
    public async Task<ActionResult<IngredientDto>> SetStock(
        int id,
        UpdateStockRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var ingredient = await inventoryService.SetStockAsync(id, request.StockQuantity!.Value, cancellationToken);
        return ingredient is null ? NotFound() : Ok(ingredient);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await inventoryService.DeleteAsync(id, cancellationToken);
            return deleted ? NoContent() : NotFound();
        }
        catch (InventoryConflictException exception)
        {
            return Problem(title: "Ingredient conflict", detail: exception.Message, statusCode: StatusCodes.Status409Conflict);
        }
    }
}
