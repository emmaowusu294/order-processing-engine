using OrderProcessing.Core.Models;

namespace OrderProcessing.Core.Pricing;

// Rule 1: 5% off any line where 10 or more units were ordered.
public class BulkDiscountRule : IPricingRule
{
    // The smallest quantity that counts as "bulk".
    public const int MinimumQuantity = 10;

    // The discount rate (5%).
    public const decimal Rate = 0.05m;

    public void Apply(PricingContext context)
    {
        // Look at every line separately.
        foreach (OrderItem item in context.Order.Items)
        {
            if (item.Quantity >= MinimumQuantity)
            {
                // 5% of this line's total.
                decimal discount = item.LineTotal * Rate;
                context.AddDiscount($"Bulk discount 5% on {item.ProductName}", discount);
            }
        }
    }
}
