using ContosoPizza.Data;
using ContosoPizza.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContosoPizza.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class DashboardController(ContosoPizzaContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get(CancellationToken cancellationToken)
    {
        var totalOrders = await context.Orders.AsNoTracking().CountAsync(cancellationToken);
        var pendingOrders = await context.Orders.AsNoTracking()
            .CountAsync(order => order.Status == Models.OrderStatus.Pending, cancellationToken);
        var totalRevenue = await context.Orders.AsNoTracking()
            .Where(order => order.Status == Models.OrderStatus.Confirmed)
            .SumAsync(order => (decimal?)order.Total, cancellationToken) ?? 0m;
        var lowStockAlerts = await context.Ingredients.AsNoTracking()
            .Where(ingredient => ingredient.StockQuantity <= ingredient.LowStockThreshold)
            .OrderBy(ingredient => ingredient.Name)
            .Select(ingredient => new LowStockAlertDto(
                ingredient.Name,
                ingredient.StockQuantity,
                ingredient.LowStockThreshold,
                ingredient.StockQuantity == 0 ? "OutOfStock" : "LowStock"))
            .ToListAsync(cancellationToken);
        var totalPizzas = await context.Pizzas.AsNoTracking().CountAsync(cancellationToken);
        return Ok(new DashboardDto(totalPizzas, totalOrders, totalRevenue, pendingOrders, lowStockAlerts));
    }
}
