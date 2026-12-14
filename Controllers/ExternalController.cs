using ContosoPizza.Dtos;
using ContosoPizza.Services;
using Microsoft.AspNetCore.Mvc;

namespace ContosoPizza.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ExternalController(IExternalProductService externalProductService) : ControllerBase
{
    [HttpGet("products")]
    public async Task<ActionResult<ExternalProductResponse>> GetProducts(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await externalProductService.GetProductsAsync(cancellationToken));
        }
        catch (ExternalProductException exception)
        {
            return Problem(
                title: "External product service unavailable",
                detail: "The sample menu could not be loaded. Please retry in a moment.",
                statusCode: StatusCodes.Status502BadGateway,
                extensions: new Dictionary<string, object?> { ["reason"] = exception.Message });
        }
    }
}
