using System.ComponentModel.DataAnnotations;

namespace ContosoPizza.Dtos;

public class CreateIngredientRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(20, MinimumLength = 1)]
    public string Unit { get; set; } = string.Empty;

    [Required]
    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal? StockQuantity { get; set; }

    [Required]
    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal? LowStockThreshold { get; set; }
}
