using ContosoPizza.Models;
using Microsoft.EntityFrameworkCore;

namespace ContosoPizza.Data;

public static class SeedData
{
    public static async Task InitializeAsync(ContosoPizzaContext context, CancellationToken cancellationToken = default)
    {
        if (!await context.Pizzas.AnyAsync(cancellationToken))
        {
            context.Pizzas.AddRange(
                new Pizza { Name = "Margherita", Description = "Classic tomato, cheese, and basil.", Category = "Vegetarian", Size = "Medium", Price = 299m, IsAvailable = true, IsLocal = true },
                new Pizza { Name = "Farmhouse", Description = "A hearty mix of vegetables and cheese.", Category = "Vegetarian", Size = "Large", Price = 399m, IsAvailable = true, IsLocal = true },
                new Pizza { Name = "Pepperoni", Description = "Pepperoni with rich tomato sauce and cheese.", Category = "Non-Vegetarian", Size = "Medium", Price = 429m, IsAvailable = true, IsLocal = true },
                new Pizza { Name = "Veggie Supreme", Description = "A generous selection of fresh vegetables.", Category = "Vegetarian", Size = "Large", Price = 419m, IsAvailable = true, IsLocal = true },
                new Pizza { Name = "Cheese Burst", Description = "A cheese-filled crust with extra cheese topping.", Category = "Vegetarian", Size = "Medium", Price = 449m, IsAvailable = true, IsLocal = true },
                new Pizza { Name = "BBQ Chicken", Description = "Grilled chicken with smoky barbecue toppings.", Category = "Non-Vegetarian", Size = "Large", Price = 479m, IsAvailable = true, IsLocal = true },
                new Pizza { Name = "Mexican Green Wave", Description = "Mexican-inspired vegetables with a spicy finish.", Category = "Vegetarian", Size = "Medium", Price = 389m, IsAvailable = true, IsLocal = true },
                new Pizza { Name = "Paneer Tikka", Description = "Tandoori-style paneer with savory toppings.", Category = "Vegetarian", Size = "Medium", Price = 429m, IsAvailable = true, IsLocal = true });

            await context.SaveChangesAsync(cancellationToken);
        }

        if (!await context.Ingredients.AnyAsync(cancellationToken))
        {
            context.Ingredients.AddRange(
                new Ingredient { Name = "Flour", Unit = "kg", StockQuantity = 250m, LowStockThreshold = 30m },
                new Ingredient { Name = "Cheese", Unit = "kg", StockQuantity = 40m, LowStockThreshold = 10m },
                new Ingredient { Name = "Tomato Sauce", Unit = "kg", StockQuantity = 35m, LowStockThreshold = 8m },
                new Ingredient { Name = "Vegetables", Unit = "kg", StockQuantity = 25m, LowStockThreshold = 6m },
                new Ingredient { Name = "Pepperoni", Unit = "kg", StockQuantity = 0.5m, LowStockThreshold = 1m },
                new Ingredient { Name = "Chicken", Unit = "kg", StockQuantity = 20m, LowStockThreshold = 5m },
                new Ingredient { Name = "Paneer", Unit = "kg", StockQuantity = 15m, LowStockThreshold = 4m },
                new Ingredient { Name = "Toppings", Unit = "kg", StockQuantity = 30m, LowStockThreshold = 8m });

            await context.SaveChangesAsync(cancellationToken);
        }

        if (!await context.PizzaIngredients.AnyAsync(cancellationToken))
        {
            var pizzas = await context.Pizzas.ToDictionaryAsync(pizza => pizza.Name!, cancellationToken);
            var ingredients = await context.Ingredients.ToDictionaryAsync(ingredient => ingredient.Name, cancellationToken);
            var recipeDefinitions = new (string Pizza, string Ingredient, decimal Quantity)[]
            {
                ("Margherita", "Flour", 0.25m), ("Margherita", "Cheese", 0.12m), ("Margherita", "Tomato Sauce", 0.10m), ("Margherita", "Toppings", 0.03m),
                ("Farmhouse", "Flour", 0.30m), ("Farmhouse", "Cheese", 0.15m), ("Farmhouse", "Tomato Sauce", 0.12m), ("Farmhouse", "Vegetables", 0.15m), ("Farmhouse", "Toppings", 0.04m),
                ("Pepperoni", "Flour", 0.25m), ("Pepperoni", "Cheese", 0.13m), ("Pepperoni", "Tomato Sauce", 0.10m), ("Pepperoni", "Pepperoni", 0.08m), ("Pepperoni", "Toppings", 0.03m),
                ("Veggie Supreme", "Flour", 0.30m), ("Veggie Supreme", "Cheese", 0.15m), ("Veggie Supreme", "Tomato Sauce", 0.12m), ("Veggie Supreme", "Vegetables", 0.18m), ("Veggie Supreme", "Toppings", 0.05m),
                ("Cheese Burst", "Flour", 0.25m), ("Cheese Burst", "Cheese", 0.22m), ("Cheese Burst", "Tomato Sauce", 0.10m), ("Cheese Burst", "Toppings", 0.03m),
                ("BBQ Chicken", "Flour", 0.30m), ("BBQ Chicken", "Cheese", 0.15m), ("BBQ Chicken", "Chicken", 0.16m), ("BBQ Chicken", "Vegetables", 0.06m), ("BBQ Chicken", "Toppings", 0.06m),
                ("Mexican Green Wave", "Flour", 0.25m), ("Mexican Green Wave", "Cheese", 0.12m), ("Mexican Green Wave", "Tomato Sauce", 0.10m), ("Mexican Green Wave", "Vegetables", 0.15m), ("Mexican Green Wave", "Toppings", 0.06m),
                ("Paneer Tikka", "Flour", 0.25m), ("Paneer Tikka", "Cheese", 0.10m), ("Paneer Tikka", "Tomato Sauce", 0.08m), ("Paneer Tikka", "Paneer", 0.15m), ("Paneer Tikka", "Vegetables", 0.05m), ("Paneer Tikka", "Toppings", 0.04m)
            };

            var recipes = recipeDefinitions
                .Where(definition => pizzas.ContainsKey(definition.Pizza) && ingredients.ContainsKey(definition.Ingredient))
                .Select(definition => new PizzaIngredient
                {
                    PizzaId = pizzas[definition.Pizza].Id,
                    IngredientId = ingredients[definition.Ingredient].Id,
                    QuantityRequired = definition.Quantity
                });

            context.PizzaIngredients.AddRange(recipes);
            await context.SaveChangesAsync(cancellationToken);
        }

        if (!await context.Coupons.AnyAsync(cancellationToken))
        {
            context.Coupons.AddRange(
                new Coupon { Code = "SAVE10", Percent = 10m, MinOrderAmount = 0m, IsActive = true },
                new Coupon { Code = "WELCOME20", Percent = 20m, MinOrderAmount = 500m, IsActive = true });

            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
