namespace ContosoPizza.Models;

public class Coupon
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public decimal Percent { get; set; }
    public decimal MinOrderAmount { get; set; }
    public bool IsActive { get; set; }
}
