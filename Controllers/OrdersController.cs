using ContosoPizza.Dtos;
using ContosoPizza.Models;
using ContosoPizza.Services;
using Microsoft.AspNetCore.Mvc;

namespace ContosoPizza.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class OrdersController(IOrderService orderService) : ControllerBase
{
    [HttpPost("preview")]
    public async Task<ActionResult<InvoiceDto>> Preview(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await orderService.PreviewInvoiceAsync(request, cancellationToken));
        }
        catch (OrderServiceException exception)
        {
            return Problem(title: exception.Title, detail: exception.Message, statusCode: exception.StatusCode);
        }
    }

    [HttpPost]
    public async Task<ActionResult<InvoiceDto>> Confirm(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var invoice = await orderService.ConfirmOrderAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetInvoice), new { id = invoice.OrderId }, invoice);
        }
        catch (OrderServiceException exception)
        {
            return Problem(title: exception.Title, detail: exception.Message, statusCode: exception.StatusCode);
        }
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderSummaryDto>>> GetAll(
        [FromQuery] string? status,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int? customerId,
        CancellationToken cancellationToken)
    {
        OrderStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<OrderStatus>(status, true, out var value) || !Enum.IsDefined(value))
            {
                return Problem(title: "Invalid order status", detail: "Status must be Pending, Confirmed, or Cancelled.",
                    statusCode: StatusCodes.Status400BadRequest);
            }
            parsedStatus = value;
        }

        if (from.HasValue && to.HasValue && from > to)
        {
            return Problem(title: "Invalid date range", detail: "The from date must not be after the to date.",
                statusCode: StatusCodes.Status400BadRequest);
        }
        if (customerId <= 0)
        {
            return Problem(title: "Invalid customer ID", detail: "Customer ID must be positive.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        return Ok(await orderService.GetOrdersAsync(parsedStatus, from, to, customerId, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InvoiceDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var invoice = await orderService.GetOrderByIdAsync(id, cancellationToken);
        return invoice is null
            ? Problem(title: "Order not found", detail: $"Order {id} does not exist.", statusCode: StatusCodes.Status404NotFound)
            : Ok(invoice);
    }

    [HttpGet("{id:int}/invoice")]
    public async Task<ActionResult<InvoiceDto>> GetInvoice(int id, CancellationToken cancellationToken)
    {
        var invoice = await orderService.GetInvoiceAsync(id, cancellationToken);
        return invoice is null
            ? Problem(title: "Order not found", detail: $"Order {id} does not exist.", statusCode: StatusCodes.Status404NotFound)
            : Ok(invoice);
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        try
        {
            return await orderService.CancelOrderAsync(id, cancellationToken)
                ? NoContent()
                : Problem(title: "Order not found", detail: $"Order {id} does not exist.", statusCode: StatusCodes.Status404NotFound);
        }
        catch (OrderServiceException exception)
        {
            return Problem(title: exception.Title, detail: exception.Message, statusCode: exception.StatusCode);
        }
    }
}
