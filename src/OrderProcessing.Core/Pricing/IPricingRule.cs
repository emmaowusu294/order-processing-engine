namespace OrderProcessing.Core.Pricing;

// A single pricing rule. Each rule looks at the order and the running total,
// and may add a discount or a fee. New rules just implement this interface.
public interface IPricingRule
{
    // Looks at the context and adds any adjustment this rule wants to make.
    void Apply(PricingContext context);
}
