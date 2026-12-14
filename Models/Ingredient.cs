namespace ContosoPizza.Models;

public class Ingredient
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal StockQuantity { get; set; }
    public decimal LowStockThreshold { get; set; }
    public ICollection<PizzaIngredient> PizzaRecipes { get; set; } = new List<PizzaIngredient>();
}
