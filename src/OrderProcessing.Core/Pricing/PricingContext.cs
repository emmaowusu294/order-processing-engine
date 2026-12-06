using OrderProcessing.Core.Models;

namespace OrderProcessing.Core.Pricing;

// The "work in progress" price of one order while the rules run.
// Rules read it and add adjustments; later rules see the effect of earlier ones.
public class PricingContext
{
    // Sets up the context for an order, starting from the sum of its line totals.
    public PricingContext(Order order)
    {
        Order = order;
        Subtotal = order.Items.Sum(item => item.LineTotal);
    }

    // The order being priced.
    public Order Order { get; }

    // Sum of all line totals before any rule ran.
    public decimal Subtotal { get; }

    // Discounts (negative) and fees (positive) added so far, in order.
    public List<PriceAdjustment> Adjustments { get; } = new();

    // The price right now: subtotal plus everything added so far.
    public decimal CurrentTotal => Subtotal + Adjustments.Sum(a => a.Amount);

    // Adds a discount. Pass a positive amount; it is stored as negative.
    public void AddDiscount(string description, decimal amount)
    {
        Adjustments.Add(new PriceAdjustment(description, -amount));
    }

    // Adds a fee such as delivery.
    public void AddFee(string description, decimal amount)
    {
        Adjustments.Add(new PriceAdjustment(description, amount));
    }
}
