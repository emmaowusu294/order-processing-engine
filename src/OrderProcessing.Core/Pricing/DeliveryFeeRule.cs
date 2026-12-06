namespace OrderProcessing.Core.Pricing;

// Rule 3: add a GHS 20 delivery fee when the order is under GHS 100 (after discounts).
public class DeliveryFeeRule : IPricingRule
{
    // Orders strictly below this amount pay delivery.
    public const decimal Threshold = 100m;

    // The flat delivery fee.
    public const decimal Fee = 20m;

    public void Apply(PricingContext context)
    {
        // CurrentTotal already includes every discount applied before this rule.
        if (context.CurrentTotal < Threshold)
        {
            context.AddFee("Delivery fee", Fee);
        }
    }
}
