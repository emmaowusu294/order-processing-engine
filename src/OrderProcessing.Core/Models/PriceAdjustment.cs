namespace OrderProcessing.Core.Models;

// One change made to an order's price by a pricing rule.
// A discount has a negative Amount, a fee has a positive Amount.
public record PriceAdjustment(string Description, decimal Amount)
{
    // True when this adjustment lowers the price.
    public bool IsDiscount => Amount < 0;
}
