using ContosoPizza.Data;
using ContosoPizza.Dtos;
using ContosoPizza.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContosoPizza.Controllers;

[ApiController]
[Route("api/[controller]")]
[Route("[controller]")]
public class PizzaController(ContosoPizzaContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PizzaResponseDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? category,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] string? size,
        [FromQuery] bool? isAvailable,
        [FromQuery] string? sortBy,
        CancellationToken cancellationToken)
    {
        if (minPrice < 0 || maxPrice < 0 || (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice))
        {
            return Problem(
                title: "Invalid price range",
                detail: "Prices must be non-negative and the minimum price cannot exceed the maximum price.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var normalizedSort = sortBy?.Trim().ToLowerInvariant();
        if (normalizedSort is not null && normalizedSort is not ("price" or "popularity" or "sales"))
        {
            return Problem(
                title: "Invalid sort option",
                detail: "Sort by price, popularity, or sales.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var query = context.Pizzas.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(pizza => pizza.Name != null && pizza.Name.Contains(search));
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(pizza => pizza.Category == category);
        if (minPrice.HasValue)
            query = query.Where(pizza => pizza.Price >= minPrice.Value);
        if (maxPrice.HasValue)
            query = query.Where(pizza => pizza.Price <= maxPrice.Value);
        if (!string.IsNullOrWhiteSpace(size))
            query = query.Where(pizza => pizza.Size == size);
        if (isAvailable.HasValue)
            query = query.Where(pizza => pizza.IsAvailable == isAvailable.Value);

        var pizzas = await query.ToListAsync(cancellationToken);
        if (normalizedSort == "price")
        {
            pizzas = pizzas.OrderBy(pizza => pizza.Price).ToList();
        }
        else if (normalizedSort is "popularity" or "sales")
        {
            var salesByPizza = await context.OrderItems
                .Where(item => item.Order.Status == OrderStatus.Confirmed)
                .GroupBy(item => item.PizzaId)
                .Select(group => new
                {
                    PizzaId = group.Key,
                    Popularity = group.Count(),
                    Sales = group.Sum(item => item.Quantity)
                })
                .ToDictionaryAsync(item => item.PizzaId, cancellationToken);

            pizzas = normalizedSort == "popularity"
                ? pizzas.OrderByDescending(pizza => salesByPizza.GetValueOrDefault(pizza.Id)?.Popularity ?? 0).ToList()
                : pizzas.OrderByDescending(pizza => salesByPizza.GetValueOrDefault(pizza.Id)?.Sales ?? 0).ToList();
        }

        return pizzas.Select(ToResponse).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PizzaResponseDto>> Get(int id, CancellationToken cancellationToken)
    {
        var pizza = await context.Pizzas.AsNoTracking().SingleOrDefaultAsync(pizza => pizza.Id == id, cancellationToken);
        return pizza is null ? NotFound() : ToResponse(pizza);
    }

    [HttpPost]
    public async Task<ActionResult<PizzaResponseDto>> Create(PizzaRequestDto request, CancellationToken cancellationToken)
    {
        var pizza = new Pizza
        {
            Name = request.Name,
            Description = request.Description,
            Category = request.Category,
            Size = request.Size,
            Price = request.Price,
            IsAvailable = request.IsAvailable,
            IsLocal = true,
            IsGlutenFree = request.IsGlutenFree
        };

        context.Pizzas.Add(pizza);
        await context.SaveChangesAsync(cancellationToken);
        return Created($"/api/Pizza/{pizza.Id}", ToResponse(pizza));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, PizzaRequestDto request, CancellationToken cancellationToken)
    {
        var pizza = await context.Pizzas.SingleOrDefaultAsync(pizza => pizza.Id == id, cancellationToken);
        if (pizza is null)
            return NotFound();

        pizza.Name = request.Name;
        pizza.Description = request.Description;
        pizza.Category = request.Category;
        pizza.Size = request.Size;
        pizza.Price = request.Price;
        pizza.IsAvailable = request.IsAvailable;
        pizza.IsGlutenFree = request.IsGlutenFree;

        await context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var pizza = await context.Pizzas.SingleOrDefaultAsync(pizza => pizza.Id == id, cancellationToken);
        if (pizza is null)
            return NotFound();

        if (await context.OrderItems.AnyAsync(item => item.PizzaId == id, cancellationToken))
        {
            return Problem(
                title: "Pizza cannot be deleted",
                detail: "This pizza is referenced by an order and cannot be removed.",
                statusCode: StatusCodes.Status409Conflict);
        }

        context.Pizzas.Remove(pizza);
        await context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static PizzaResponseDto ToResponse(Pizza pizza) => new(
        pizza.Id,
        pizza.Name,
        pizza.Description,
        pizza.Category,
        pizza.Size,
        pizza.Price,
        pizza.IsAvailable,
        pizza.IsLocal,
        pizza.IsGlutenFree);
}