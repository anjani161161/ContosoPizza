using ContosoPizza.Data;
using ContosoPizza.Dtos;
using ContosoPizza.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace ContosoPizza.Services;

public sealed class OrderService(
    ContosoPizzaContext context,
    IInventoryService inventoryService,
    Action<Order> orderConfirmed) : IOrderService
{
    public const decimal AutomaticDiscountThreshold = 1500m;
    public const decimal AutomaticDiscountPercent = 5m;

    public async Task<InvoiceDto> PreviewInvoiceAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var normalizedItems = NormalizeItems(request);
        var pizzaData = await LoadAvailablePizzasAsync(normalizedItems, cancellationToken);
        var (customerName, customerId) = await ResolvePreviewCustomerAsync(request, cancellationToken);
        var subtotal = CalculateSubtotal(normalizedItems, pizzaData);
        var (discount, discountLabel) = await CalculateDiscountAsync(subtotal, request.CouponCode, cancellationToken);
        var totals = InvoiceCalculator.Calculate(subtotal, discount);
        var lines = BuildLines(normalizedItems, pizzaData);

        return new InvoiceDto(null, customerName ?? (customerId is null ? null : "Customer #" + customerId), lines,
            totals.Subtotal, totals.Discount, discountLabel, totals.Tax, totals.Total, OrderStatus.Pending, DateTime.UtcNow);
    }

    public async Task<InvoiceDto> ConfirmOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var normalizedItems = NormalizeItems(request);
        var pizzaData = await LoadAvailablePizzasAsync(normalizedItems, cancellationToken);
        var (_, customerId) = await ResolvePreviewCustomerAsync(request, cancellationToken);
        var subtotal = CalculateSubtotal(normalizedItems, pizzaData);
        var (discount, _) = await CalculateDiscountAsync(subtotal, request.CouponCode, cancellationToken);
        var totals = InvoiceCalculator.Calculate(subtotal, discount);

        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        Order order;
        try
        {
            var stockValidation = await inventoryService.ValidateStockForOrderAsync(normalizedItems, cancellationToken);
            if (!stockValidation.IsValid)
            {
                var shortageDetails = string.Join("; ", stockValidation.Shortages.Select(shortage =>
                    $"{shortage.IngredientName}: required {shortage.Required}, available {shortage.Available}"));
                throw new OrderServiceException(StatusCodes.Status400BadRequest, "Insufficient ingredient stock", shortageDetails);
            }

            var customer = await ResolveOrCreateCustomerAsync(request, customerId, cancellationToken);
            order = new Order
            {
                CustomerId = customer?.Id,
                Customer = customer,
                CreatedAt = DateTime.UtcNow,
                Status = OrderStatus.Confirmed,
                CouponCode = string.IsNullOrWhiteSpace(request.CouponCode) ? null : request.CouponCode.Trim().ToUpperInvariant(),
                Subtotal = totals.Subtotal,
                Discount = totals.Discount,
                Tax = totals.Tax,
                Total = totals.Total
            };

            foreach (var item in normalizedItems)
            {
                var pizza = pizzaData[item.PizzaId];
                order.Items.Add(new OrderItem
                {
                    PizzaId = pizza.Id,
                    Quantity = item.Quantity,
                    UnitPrice = pizza.Price
                });
            }

            context.Orders.Add(order);
            await inventoryService.DeductStockAsync(normalizedItems, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (OrderServiceException)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        catch (StockConcurrencyException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw new OrderServiceException(StatusCodes.Status409Conflict, "Stock changed during order confirmation", exception.Message);
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw new OrderServiceException(StatusCodes.Status409Conflict, "Order could not be saved", exception.GetBaseException().Message);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        orderConfirmed(order);
        return await LoadInvoiceAsync(order.Id, cancellationToken)
            ?? throw new InvalidOperationException("The confirmed order could not be loaded after commit.");
    }

    public async Task<IReadOnlyList<OrderSummaryDto>> GetOrdersAsync(
        OrderStatus? status,
        DateTime? from,
        DateTime? to,
        int? customerId,
        CancellationToken cancellationToken)
    {
        var query = context.Orders.AsNoTracking().Include(order => order.Customer).Include(order => order.Items).AsQueryable();
        if (status.HasValue)
            query = query.Where(order => order.Status == status.Value);
        if (from.HasValue)
            query = query.Where(order => order.CreatedAt >= from.Value);
        if (to.HasValue)
            query = query.Where(order => order.CreatedAt <= to.Value);
        if (customerId.HasValue)
            query = query.Where(order => order.CustomerId == customerId.Value);

        var orders = await query.OrderByDescending(order => order.CreatedAt).ToListAsync(cancellationToken);
        return orders.Select(ToSummary).ToList();
    }

    public async Task<InvoiceDto?> GetOrderByIdAsync(int id, CancellationToken cancellationToken) =>
        await LoadInvoiceAsync(id, cancellationToken);

    public async Task<InvoiceDto?> GetInvoiceAsync(int id, CancellationToken cancellationToken) =>
        await LoadInvoiceAsync(id, cancellationToken);

    public async Task<bool> CancelOrderAsync(int id, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            var order = await context.Orders
                .Include(order => order.Items)
                .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);
            if (order is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return false;
            }

            if (order.Status == OrderStatus.Cancelled)
                throw new OrderServiceException(StatusCodes.Status409Conflict, "Order already cancelled", "This order has already been cancelled.");

            if (order.Status == OrderStatus.Confirmed)
                await RestoreStockAsync(order.Items, cancellationToken);

            order.Status = OrderStatus.Cancelled;
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private async Task<InvoiceDto?> LoadInvoiceAsync(int id, CancellationToken cancellationToken)
    {
        var order = await context.Orders
            .AsNoTracking()
            .Include(order => order.Customer)
            .Include(order => order.Items)
                .ThenInclude(item => item.Pizza)
            .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);
        return order is null ? null : ToInvoice(order);
    }

    private static List<(int PizzaId, int Quantity)> NormalizeItems(CreateOrderRequest request)
    {
        if (request.Items is null || request.Items.Count == 0)
            throw new OrderServiceException(StatusCodes.Status400BadRequest, "Invalid order", "At least one pizza is required.");
        if (request.Items.Any(item => item is null || item.PizzaId <= 0 || item.Quantity <= 0))
            throw new OrderServiceException(StatusCodes.Status400BadRequest, "Invalid order", "Pizza IDs and quantities must be positive whole numbers.");

        var mergedItems = new List<(int PizzaId, int Quantity)>();
        foreach (var group in request.Items.GroupBy(item => item.PizzaId))
        {
            var quantity = group.Sum(item => (long)item.Quantity);
            if (quantity > int.MaxValue)
                throw new OrderServiceException(StatusCodes.Status400BadRequest, "Invalid order", "Combined pizza quantity is too large.");

            mergedItems.Add((group.Key, (int)quantity));
        }

        return mergedItems;
    }

    private async Task<Dictionary<int, Pizza>> LoadAvailablePizzasAsync(
        IReadOnlyCollection<(int PizzaId, int Quantity)> items,
        CancellationToken cancellationToken)
    {
        var ids = items.Select(item => item.PizzaId).ToArray();
        var pizzas = await context.Pizzas.AsNoTracking().Where(pizza => ids.Contains(pizza.Id)).ToListAsync(cancellationToken);
        var found = pizzas.ToDictionary(pizza => pizza.Id);
        var missing = ids.Where(id => !found.ContainsKey(id)).ToArray();
        if (missing.Length > 0)
            throw new OrderServiceException(StatusCodes.Status404NotFound, "Pizza not found", $"Unknown pizza ID(s): {string.Join(", ", missing)}.");

        var unavailable = pizzas.Where(pizza => !pizza.IsAvailable).Select(pizza => pizza.Name).ToArray();
        if (unavailable.Length > 0)
            throw new OrderServiceException(StatusCodes.Status400BadRequest, "Pizza unavailable", $"Unavailable pizza(s): {string.Join(", ", unavailable)}.");

        return found;
    }

    private async Task<(string? Name, int? Id)> ResolvePreviewCustomerAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        if (request.CustomerId.HasValue)
        {
            var customer = await context.Customers.AsNoTracking()
                .SingleOrDefaultAsync(customer => customer.Id == request.CustomerId.Value, cancellationToken);
            if (customer is null)
                throw new OrderServiceException(StatusCodes.Status404NotFound, "Customer not found", "The specified customer does not exist.");
            return (customer.Name, customer.Id);
        }

        if (request.Customer is not null)
        {
            var existing = await context.Customers.AsNoTracking()
                .SingleOrDefaultAsync(customer => customer.Phone == request.Customer.Phone, cancellationToken);
            return (existing?.Name ?? request.Customer.Name, existing?.Id);
        }

        return (null, null);
    }

    private async Task<Customer?> ResolveOrCreateCustomerAsync(
        CreateOrderRequest request,
        int? resolvedCustomerId,
        CancellationToken cancellationToken)
    {
        if (resolvedCustomerId.HasValue)
            return await context.Customers.SingleAsync(customer => customer.Id == resolvedCustomerId.Value, cancellationToken);
        if (request.Customer is null)
            return null;

        var customer = await context.Customers.SingleOrDefaultAsync(
            existing => existing.Phone == request.Customer.Phone,
            cancellationToken);
        if (customer is not null)
            return customer;

        customer = new Customer
        {
            Name = request.Customer.Name.Trim(),
            Phone = request.Customer.Phone,
            Email = request.Customer.Email.Trim()
        };
        context.Customers.Add(customer);
        return customer;
    }

    private async Task<(decimal Discount, string? Label)> CalculateDiscountAsync(
        decimal subtotal,
        string? couponCode,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(couponCode))
        {
            var normalizedCode = couponCode.Trim().ToUpperInvariant();
            var coupon = await context.Coupons.AsNoTracking()
                .SingleOrDefaultAsync(candidate => candidate.Code.ToUpper() == normalizedCode, cancellationToken);
            if (coupon is null)
                throw new OrderServiceException(StatusCodes.Status400BadRequest, "Invalid coupon", $"Coupon '{couponCode}' does not exist.");
            if (!coupon.IsActive)
                throw new OrderServiceException(StatusCodes.Status400BadRequest, "Invalid coupon", $"Coupon '{coupon.Code}' is inactive.");
            if (subtotal < coupon.MinOrderAmount)
                throw new OrderServiceException(StatusCodes.Status400BadRequest, "Invalid coupon", $"Coupon '{coupon.Code}' requires a minimum subtotal of {coupon.MinOrderAmount:0.00}.");
            if (coupon.Percent is < 0 or > 100)
                throw new OrderServiceException(StatusCodes.Status400BadRequest, "Invalid coupon", $"Coupon '{coupon.Code}' has an invalid discount percentage.");

            return (DiscountFactory.Create(coupon.Percent)(subtotal), $"Coupon {coupon.Code}");
        }

        if (subtotal >= AutomaticDiscountThreshold)
            return (DiscountFactory.Create(AutomaticDiscountPercent)(subtotal), $"Automatic {AutomaticDiscountPercent}% discount");
        return (0m, null);
    }

    private static decimal CalculateSubtotal(
        IReadOnlyCollection<(int PizzaId, int Quantity)> items,
        IReadOnlyDictionary<int, Pizza> pizzas) =>
        Math.Round(items.Sum(item => pizzas[item.PizzaId].Price * item.Quantity), 2, MidpointRounding.AwayFromZero);

    private static IReadOnlyList<InvoiceLineItemDto> BuildLines(
        IReadOnlyCollection<(int PizzaId, int Quantity)> items,
        IReadOnlyDictionary<int, Pizza> pizzas) =>
        items.Select(item =>
        {
            var pizza = pizzas[item.PizzaId];
            return new InvoiceLineItemDto(
                pizza.Name ?? string.Empty,
                pizza.Price,
                item.Quantity,
                Math.Round(pizza.Price * item.Quantity, 2, MidpointRounding.AwayFromZero));
        }).ToList();

    private async Task RestoreStockAsync(ICollection<OrderItem> items, CancellationToken cancellationToken)
    {
        var orderItems = items.Select(item => (item.PizzaId, item.Quantity)).ToArray();
        var quantityByPizza = orderItems
            .GroupBy(item => item.PizzaId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Quantity));
        var recipes = await context.PizzaIngredients
            .Where(recipe => quantityByPizza.Keys.Contains(recipe.PizzaId))
            .ToListAsync(cancellationToken);
        var requiredByIngredient = recipes
            .GroupBy(recipe => recipe.IngredientId)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(recipe => recipe.QuantityRequired * quantityByPizza[recipe.PizzaId]));
        var ingredients = await context.Ingredients
            .Where(ingredient => requiredByIngredient.Keys.Contains(ingredient.Id))
            .ToDictionaryAsync(ingredient => ingredient.Id, cancellationToken);

        if (ingredients.Count != requiredByIngredient.Count)
            throw new OrderServiceException(StatusCodes.Status409Conflict, "Cannot restore stock", "An ingredient required by this order no longer exists.");

        foreach (var requirement in requiredByIngredient)
            ingredients[requirement.Key].StockQuantity += requirement.Value;
    }

    private static InvoiceDto ToInvoice(Order order)
    {
        var lines = order.Items.Select(item => new InvoiceLineItemDto(
            item.Pizza?.Name ?? string.Empty,
            item.UnitPrice,
            item.Quantity,
            Math.Round(item.UnitPrice * item.Quantity, 2, MidpointRounding.AwayFromZero))).ToList();
        var label = order.CouponCode is not null
            ? $"Coupon {order.CouponCode}"
            : order.Discount > 0 && order.Subtotal >= AutomaticDiscountThreshold
                ? $"Automatic {AutomaticDiscountPercent}% discount"
                : null;

        return new InvoiceDto(order.Id, order.Customer?.Name, lines, order.Subtotal, order.Discount, label,
            order.Tax, order.Total, order.Status, order.CreatedAt);
    }

    private static OrderSummaryDto ToSummary(Order order) => new(
        order.Id,
        order.CustomerId,
        order.Customer?.Name,
        order.CreatedAt,
        order.Status,
        order.Total,
        order.Items.Count);
}
