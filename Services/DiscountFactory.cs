namespace ContosoPizza.Services;

public sealed class DiscountCalculator(Func<decimal, decimal> apply, Func<int> usageCount)
{
    public decimal Apply(decimal subtotal) => apply(subtotal);
    public int TimesApplied => usageCount();
}

public static class DiscountFactory
{
    public static Func<decimal, decimal> Create(decimal percent, decimal minOrderAmount = 0) =>
        CreateWithUsage(percent, minOrderAmount).Apply;

    public static DiscountCalculator CreateWithUsage(decimal percent, decimal minOrderAmount = 0)
    {
        if (percent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(percent), "Percent must be between 0 and 100.");
        if (minOrderAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(minOrderAmount), "Minimum order amount cannot be negative.");

        var applications = 0;
        decimal Apply(decimal subtotal)
        {
            if (subtotal < 0)
                throw new ArgumentOutOfRangeException(nameof(subtotal), "Subtotal cannot be negative.");

            applications++;
            if (subtotal < minOrderAmount)
                return 0m;

            return Math.Round(subtotal * percent / 100m, 2, MidpointRounding.AwayFromZero);
        }

        return new DiscountCalculator(Apply, () => applications);
    }
}
