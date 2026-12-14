using ContosoPizza.Data;
using ContosoPizza.Dtos;
using ContosoPizza.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace ContosoPizza.Services;

public sealed class CustomerService(ContosoPizzaContext context) : ICustomerService
{
    public async Task<IReadOnlyList<CustomerDto>> GetAllAsync(string? search, CancellationToken cancellationToken)
    {
        var query = context.Customers.AsNoTracking().Include(customer => customer.Orders).ThenInclude(order => order.Items).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(customer => customer.Name.Contains(term) || customer.Phone.Contains(term));
        }

        var customers = await query.OrderBy(customer => customer.Name).ToListAsync(cancellationToken);
        return customers.Select(ToDto).ToList();
    }

    public async Task<CustomerDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await context.Customers
            .AsNoTracking()
            .Include(customer => customer.Orders)
                .ThenInclude(order => order.Items)
            .SingleOrDefaultAsync(customer => customer.Id == id, cancellationToken);
        return customer is null ? null : ToDto(customer);
    }

    public async Task<CustomerDto> CreateAsync(CustomerRequestDto request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await EnsurePhoneAvailableAsync(request.Phone, null, cancellationToken);
        var customer = new Customer { Name = request.Name.Trim(), Phone = request.Phone, Email = request.Email.Trim() };
        context.Customers.Add(customer);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToDto(customer);
    }

    public async Task<CustomerDto?> UpdateAsync(int id, UpdateCustomerRequestDto request, CancellationToken cancellationToken)
    {
        var customer = await context.Customers.SingleOrDefaultAsync(customer => customer.Id == id, cancellationToken);
        if (customer is null)
            return null;

        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await EnsurePhoneAvailableAsync(request.Phone, id, cancellationToken);
        customer.Name = request.Name.Trim();
        customer.Phone = request.Phone;
        customer.Email = request.Email.Trim();
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    private async Task EnsurePhoneAvailableAsync(string phone, int? excludingId, CancellationToken cancellationToken)
    {
        if (await context.Customers.AnyAsync(customer => customer.Phone == phone && customer.Id != excludingId, cancellationToken))
            throw new CustomerConflictException("A customer with this phone number already exists.");
    }

    private static CustomerDto ToDto(Customer customer) => new(
        customer.Id,
        customer.Name,
        customer.Phone,
        customer.Email,
        customer.Orders
            .OrderByDescending(order => order.CreatedAt)
            .Select(order => new OrderSummaryDto(
                order.Id,
                order.CustomerId,
                customer.Name,
                order.CreatedAt,
                order.Status,
                order.Total,
                order.Items.Count))
            .ToList());
}

public sealed class CustomerConflictException(string message) : Exception(message);
