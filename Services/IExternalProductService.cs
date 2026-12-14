using ContosoPizza.Dtos;

namespace ContosoPizza.Services;

public interface IExternalProductService
{
    Task<ExternalProductResponse> GetProductsAsync(CancellationToken cancellationToken);
}

public sealed class ExternalProductException(string message, Exception innerException) : Exception(message, innerException);
