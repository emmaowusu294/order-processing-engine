using OrderProcessing.Core.Models;
using OrderProcessing.Core.Pricing;
using OrderProcessing.Core.Validation;

namespace OrderProcessing.Core.Processing;

// Sends every order through validation and pricing, keeping good and bad apart.
public class OrderProcessor
{
    private readonly OrderValidator _validator;
    private readonly PricingEngine _pricingEngine;

    // The validator and pricing engine are passed in so tests can swap them.
    public OrderProcessor(OrderValidator validator, PricingEngine pricingEngine)
    {
        _validator = validator;
        _pricingEngine = pricingEngine;
    }

    // Processes all orders. A bad order is recorded and skipped; it never stops the rest.
    public ProcessingResult Process(IReadOnlyList<Order> orders)
    {
        var processed = new List<ProcessedOrder>();
        var skipped = new List<SkippedOrder>();

        // Every id seen so far (even from skipped orders), to catch duplicates.
        var seenOrderIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (Order order in orders)
        {
            List<string> reasons = _validator.Validate(order, seenOrderIds);

            // Remember this id so a later order with the same id is flagged.
            if (order.OrderId is not null)
            {
                seenOrderIds.Add(order.OrderId);
            }

            if (reasons.Count > 0)
            {
                // Bad order: keep the reasons and move on.
                skipped.Add(new SkippedOrder(order.Position, order.OrderId, order.CustomerName, reasons));
            }
            else
            {
                // Good order: work out its price.
                processed.Add(_pricingEngine.Price(order));
            }
        }

        return new ProcessingResult
        {
            OrdersRead = orders.Count,
            Processed = processed,
            Skipped = skipped,
        };
    }
}
