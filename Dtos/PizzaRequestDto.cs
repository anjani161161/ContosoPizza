using System.ComponentModel.DataAnnotations;

namespace ContosoPizza.Dtos;

public class PizzaRequestDto
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [StringLength(100)]
    public string? Category { get; set; }

    [StringLength(50)]
    public string? Size { get; set; }

    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal Price { get; set; }

    public bool IsAvailable { get; set; } = true;
    public bool IsGlutenFree { get; set; }
}
