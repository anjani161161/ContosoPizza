using System.ComponentModel.DataAnnotations;

namespace ContosoPizza.Dtos;

public class UpdateIngredientRequest
{
    [StringLength(100, MinimumLength = 1)]
    public string? Name { get; set; }

    [StringLength(20, MinimumLength = 1)]
    public string? Unit { get; set; }

    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal? LowStockThreshold { get; set; }
}
