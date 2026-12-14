namespace ContosoPizza.Models;

public class Pizza
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Category { get; set; }
    public string? Size { get; set; }
    public decimal Price { get; set; }
    public bool IsAvailable { get; set; } = true;
    public bool IsLocal { get; set; } = true;
    public bool IsGlutenFree { get; set; }
    public ICollection<PizzaIngredient> Recipe { get; set; } = new List<PizzaIngredient>();
}