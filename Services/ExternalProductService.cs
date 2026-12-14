using System.Net.Http.Json;
using System.Text.Json;
using ContosoPizza.Dtos;

namespace ContosoPizza.Services;

public sealed class ExternalProductService(HttpClient httpClient, ILogger<ExternalProductService> logger) : IExternalProductService
{
    private const int MaxAttempts = 3;

    public async Task<ExternalProductResponse> GetProductsAsync(CancellationToken cancellationToken)
    {
        Exception? lastException = null;

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                using var response = await httpClient.GetAsync("products?limit=10", cancellationToken);
                response.EnsureSuccessStatusCode();
                var products = await response.Content.ReadFromJsonAsync<ExternalProductResponse>(cancellationToken);
                return products ?? throw new JsonException("The product service returned an empty response.");
            }
            catch (Exception exception) when (exception is HttpRequestException or JsonException or TaskCanceledException)
            {
                if (exception is OperationCanceledException && cancellationToken.IsCancellationRequested)
                    throw;

                lastException = exception;
                logger.LogWarning(exception, "External products request failed on attempt {Attempt} of {MaxAttempts}", attempt, MaxAttempts);
                if (attempt < MaxAttempts)
                    await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt), cancellationToken);
            }
        }

        throw new ExternalProductException(
            "The external product service could not be reached after three attempts.",
            lastException ?? new HttpRequestException("The external product request failed."));
    }
}
