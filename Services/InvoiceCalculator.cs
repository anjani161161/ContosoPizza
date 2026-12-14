namespace ContosoPizza.Services;

public sealed record InvoiceResult(decimal Subtotal, decimal Discount, decimal Tax, decimal Total);

public static class InvoiceCalculator
{
    public const decimal TaxRate = 0.18m;

    public static InvoiceResult Calculate(decimal subtotal, decimal discount)
    {
        if (subtotal < 0)
            throw new ArgumentException("Subtotal cannot be negative.", nameof(subtotal));
        if (discount < 0)
            throw new ArgumentException("Discount cannot be negative.", nameof(discount));
        if (discount > subtotal)
            throw new ArgumentException("Discount cannot be greater than the subtotal.", nameof(discount));

        subtotal = Math.Round(subtotal, 2, MidpointRounding.AwayFromZero);
        discount = Math.Round(discount, 2, MidpointRounding.AwayFromZero);

        var taxableAmount = subtotal - discount;
        var tax = Math.Round(taxableAmount * TaxRate, 2, MidpointRounding.AwayFromZero);
        var total = Math.Round(taxableAmount + tax, 2, MidpointRounding.AwayFromZero);
        return new InvoiceResult(subtotal, discount, tax, total);
    }
}
