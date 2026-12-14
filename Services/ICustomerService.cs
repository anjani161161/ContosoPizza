using ContosoPizza.Dtos;

namespace ContosoPizza.Services;

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerDto>> GetAllAsync(string? search, CancellationToken cancellationToken);
    Task<CustomerDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<CustomerDto> CreateAsync(CustomerRequestDto request, CancellationToken cancellationToken);
    Task<CustomerDto?> UpdateAsync(int id, UpdateCustomerRequestDto request, CancellationToken cancellationToken);
}
