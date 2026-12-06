using OrderProcessing.Core.Models;

namespace OrderProcessing.Core.Pricing;

// Runs a list of pricing rules, one after another, on a valid order.
public class PricingEngine
{
    // The rules, kept in the order they must run.
    private readonly IReadOnlyList<IPricingRule> _rules;

    // Pass in any rules you like; they run in the order given.
    public PricingEngine(IEnumerable<IPricingRule> rules)
    {
        _rules = rules.ToList();
    }

    // The standard rule set. To add a new rule, write a new class and add it here.
    public static PricingEngine CreateDefault()
    {
        return new PricingEngine(new IPricingRule[]
        {
            new BulkDiscountRule(),     // 1. per-line bulk discount
            new BigOrderDiscountRule(), // 2. whole-order discount
            new DeliveryFeeRule(),      // 3. small-order delivery fee
        });
    }

    // Prices one order. The order must already have passed validation.
    public ProcessedOrder Price(Order order)
    {
        var context = new PricingContext(order);

        // Each rule sees the adjustments made by the rules before it.
        foreach (IPricingRule rule in _rules)
        {
            rule.Apply(context);
        }

        // Copy the results into the final, read-only shape.
        return new ProcessedOrder
        {
            OrderId = order.OrderId!,
            CustomerName = order.CustomerName!.Trim(),
            OrderDate = order.OrderDate!.Value,
            Items = order.Items,
            Subtotal = context.Subtotal,
            Adjustments = context.Adjustments,
        };
    }
}
