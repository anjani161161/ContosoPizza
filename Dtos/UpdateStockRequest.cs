using System.ComponentModel.DataAnnotations;

namespace ContosoPizza.Dtos;

public class UpdateStockRequest
{
    [Required]
    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal? StockQuantity { get; set; }
}
