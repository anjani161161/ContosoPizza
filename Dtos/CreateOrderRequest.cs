using System.ComponentModel.DataAnnotations;

namespace ContosoPizza.Dtos;

public class CreateOrderRequest : IValidatableObject
{
    public int? CustomerId { get; set; }

    public CustomerRequestDto? Customer { get; set; }

    public string? CouponCode { get; set; }

    [Required]
    [MinLength(1)]
    public List<OrderItemRequest> Items { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CustomerId.HasValue && Customer is not null)
            yield return new ValidationResult("Provide either CustomerId or inline customer details, not both.", [nameof(CustomerId), nameof(Customer)]);

        if (Customer is not null)
        {
            var nestedResults = new List<ValidationResult>();
            Validator.TryValidateObject(Customer, new ValidationContext(Customer), nestedResults, validateAllProperties: true);
            foreach (var result in nestedResults)
            {
                yield return new ValidationResult(
                    result.ErrorMessage,
                    result.MemberNames.Select(member => $"{nameof(Customer)}.{member}"));
            }
        }
    }
}

public class OrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int PizzaId { get; set; }

    [Range(1, int.MaxValue)]
    [System.Text.Json.Serialization.JsonConverter(typeof(PositiveIntegerJsonConverter))]
    public int Quantity { get; set; }
}
