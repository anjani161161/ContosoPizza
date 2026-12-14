using ContosoPizza.Dtos;
using ContosoPizza.Services;
using Microsoft.AspNetCore.Mvc;

namespace ContosoPizza.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CustomersController(ICustomerService customerService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CustomerDto>>> GetAll(
        [FromQuery] string? search,
        CancellationToken cancellationToken) =>
        Ok(await customerService.GetAllAsync(search, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CustomerDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var customer = await customerService.GetByIdAsync(id, cancellationToken);
        return customer is null
            ? Problem(title: "Customer not found", detail: $"Customer {id} does not exist.", statusCode: StatusCodes.Status404NotFound)
            : Ok(customer);
    }

    [HttpPost]
    public async Task<ActionResult<CustomerDto>> Create(CustomerRequestDto request, CancellationToken cancellationToken)
    {
        try
        {
            var customer = await customerService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer);
        }
        catch (CustomerConflictException exception)
        {
            return Problem(title: "Customer conflict", detail: exception.Message, statusCode: StatusCodes.Status409Conflict);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CustomerDto>> Update(
        int id,
        UpdateCustomerRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var customer = await customerService.UpdateAsync(id, request, cancellationToken);
            return customer is null
                ? Problem(title: "Customer not found", detail: $"Customer {id} does not exist.", statusCode: StatusCodes.Status404NotFound)
                : Ok(customer);
        }
        catch (CustomerConflictException exception)
        {
            return Problem(title: "Customer conflict", detail: exception.Message, statusCode: StatusCodes.Status409Conflict);
        }
    }
}
