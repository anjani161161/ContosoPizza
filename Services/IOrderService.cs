using ContosoPizza.Dtos;
using ContosoPizza.Models;

namespace ContosoPizza.Services;

public interface IOrderService
{
    Task<InvoiceDto> PreviewInvoiceAsync(CreateOrderRequest request, CancellationToken cancellationToken);
    Task<InvoiceDto> ConfirmOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<OrderSummaryDto>> GetOrdersAsync(
        OrderStatus? status,
        DateTime? from,
        DateTime? to,
        int? customerId,
        CancellationToken cancellationToken);
    Task<InvoiceDto?> GetOrderByIdAsync(int id, CancellationToken cancellationToken);
    Task<InvoiceDto?> GetInvoiceAsync(int id, CancellationToken cancellationToken);
    Task<bool> CancelOrderAsync(int id, CancellationToken cancellationToken);
}

public sealed class OrderServiceException(int statusCode, string title, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Title { get; } = title;
}
