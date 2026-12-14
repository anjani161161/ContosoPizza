using System.ComponentModel.DataAnnotations;

namespace ContosoPizza.Dtos;

public class UpdateCustomerRequestDto
{
    [Required]
    [StringLength(150, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^[0-9]{10,15}$", ErrorMessage = "Phone must contain 10 to 15 digits.")]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;
}
