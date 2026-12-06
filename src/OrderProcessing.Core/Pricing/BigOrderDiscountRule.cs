namespace OrderProcessing.Core.Pricing;

// Rule 2: 10% off the whole order when it is over GHS 500 (after bulk discounts).
public class BigOrderDiscountRule : IPricingRule
{
    // The order must be strictly above this amount.
    public const decimal Threshold = 500m;

    // The discount rate (10%).
    public const decimal Rate = 0.10m;

    public void Apply(PricingContext context)
    {
        // CurrentTotal already includes any bulk discounts applied before this rule.
        decimal total = context.CurrentTotal;

        if (total > Threshold)
        {
            context.AddDiscount("Big order discount 10%", total * Rate);
        }
    }
}
