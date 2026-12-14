using ContosoPizza.Models;
using Microsoft.EntityFrameworkCore;

namespace ContosoPizza.Data;

public class ContosoPizzaContext(DbContextOptions<ContosoPizzaContext> options) : DbContext(options)
{
    public DbSet<Pizza> Pizzas => Set<Pizza>();
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<PizzaIngredient> PizzaIngredients => Set<PizzaIngredient>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Coupon> Coupons => Set<Coupon>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Pizza>(entity =>
        {
            entity.Property(pizza => pizza.Name).IsRequired().HasMaxLength(100);
            entity.Property(pizza => pizza.Description).HasMaxLength(500);
            entity.Property(pizza => pizza.Category).HasMaxLength(100);
            entity.Property(pizza => pizza.Size).HasMaxLength(50);
            entity.Property(pizza => pizza.Price).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Ingredient>(entity =>
        {
            entity.Property(ingredient => ingredient.Name).IsRequired().HasMaxLength(100);
            entity.Property(ingredient => ingredient.Unit).IsRequired().HasMaxLength(30);
            entity.Property(ingredient => ingredient.StockQuantity).HasPrecision(18, 2);
            entity.Property(ingredient => ingredient.LowStockThreshold).HasPrecision(18, 2);
        });

        modelBuilder.Entity<PizzaIngredient>(entity =>
        {
            entity.HasKey(recipe => new { recipe.PizzaId, recipe.IngredientId });
            entity.Property(recipe => recipe.QuantityRequired).HasPrecision(18, 2);
            entity.HasOne(recipe => recipe.Pizza)
                .WithMany(pizza => pizza.Recipe)
                .HasForeignKey(recipe => recipe.PizzaId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(recipe => recipe.Ingredient)
                .WithMany(ingredient => ingredient.PizzaRecipes)
                .HasForeignKey(recipe => recipe.IngredientId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.Property(customer => customer.Name).IsRequired().HasMaxLength(150);
            entity.Property(customer => customer.Phone).IsRequired().HasMaxLength(30);
            entity.Property(customer => customer.Email).IsRequired().HasMaxLength(254);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders");
            entity.Property(order => order.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(order => order.CouponCode).HasMaxLength(50);
            entity.Property(order => order.Subtotal).HasPrecision(18, 2);
            entity.Property(order => order.Discount).HasPrecision(18, 2);
            entity.Property(order => order.Tax).HasPrecision(18, 2);
            entity.Property(order => order.Total).HasPrecision(18, 2);
            entity.HasOne(order => order.Customer)
                .WithMany(customer => customer.Orders)
                .HasForeignKey(order => order.CustomerId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne<Coupon>()
                .WithMany()
                .HasForeignKey(order => order.CouponCode)
                .HasPrincipalKey(coupon => coupon.Code)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.Property(item => item.UnitPrice).HasPrecision(18, 2);
            entity.HasOne(item => item.Order)
                .WithMany(order => order.Items)
                .HasForeignKey(item => item.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.Pizza)
                .WithMany()
                .HasForeignKey(item => item.PizzaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Coupon>(entity =>
        {
            entity.Property(coupon => coupon.Code).IsRequired().HasMaxLength(50);
            entity.Property(coupon => coupon.Percent).HasPrecision(18, 2);
            entity.Property(coupon => coupon.MinOrderAmount).HasPrecision(18, 2);
            entity.HasAlternateKey(coupon => coupon.Code);
        });
    }
}
