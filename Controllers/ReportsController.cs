using ContosoPizza.Data;
using ContosoPizza.Dtos;
using ContosoPizza.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContosoPizza.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ReportsController(ContosoPizzaContext context) : ControllerBase
{
    [HttpGet("daily")]
    public async Task<ActionResult<DailySalesDto>> GetDaily(
        [FromQuery] DateOnly? date,
        CancellationToken cancellationToken)
    {
        var reportDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = reportDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = start.AddDays(1);
        var confirmedOrders = context.Orders.AsNoTracking()
            .Where(order => order.Status == OrderStatus.Confirmed && order.CreatedAt >= start && order.CreatedAt < end);
        var orderCount = await confirmedOrders.CountAsync(cancellationToken);
        var revenue = await confirmedOrders.SumAsync(order => (decimal?)order.Total, cancellationToken) ?? 0m;

        return Ok(new DailySalesDto(reportDate, orderCount, revenue));
    }

    [HttpGet("popular")]
    public async Task<ActionResult<IReadOnlyList<PopularPizzaReportDto>>> GetPopular(CancellationToken cancellationToken)
    {
        var aggregates = await context.OrderItems.AsNoTracking()
            .Where(item => item.Order.Status == OrderStatus.Confirmed)
            .GroupBy(item => new { item.PizzaId, PizzaName = item.Pizza.Name })
            .Select(group => new
            {
                group.Key.PizzaName,
                QuantitySold = group.Sum(item => item.Quantity),
                Revenue = group.Sum(item => item.UnitPrice * item.Quantity)
            })
            .OrderByDescending(item => item.QuantitySold)
            .ThenBy(item => item.PizzaName)
            .ToListAsync(cancellationToken);
        var popular = aggregates.Select(item => new PopularPizzaReportDto(
            item.PizzaName,
            item.QuantitySold,
            item.Revenue)).ToList();

        return Ok(popular);
    }

    [HttpGet("summary")]
    public async Task<ActionResult<RevenueSummaryDto>> GetSummary(CancellationToken cancellationToken)
    {
        var allOrders = context.Orders.AsNoTracking();
        var confirmedOrders = allOrders.Where(order => order.Status == OrderStatus.Confirmed);
        var orderCount = await allOrders.CountAsync(cancellationToken);
        var confirmedCount = await confirmedOrders.CountAsync(cancellationToken);
        var totalRevenue = await confirmedOrders.SumAsync(order => (decimal?)order.Total, cancellationToken) ?? 0m;
        var cancelledCount = await allOrders.CountAsync(order => order.Status == OrderStatus.Cancelled, cancellationToken);
        var averageOrderValue = confirmedCount == 0 ? 0m : totalRevenue / confirmedCount;

        return Ok(new RevenueSummaryDto(orderCount, totalRevenue, averageOrderValue, cancelledCount));
    }
}
