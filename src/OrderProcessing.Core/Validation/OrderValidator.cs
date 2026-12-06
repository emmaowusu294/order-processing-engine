using OrderProcessing.Core.Models;

namespace OrderProcessing.Core.Validation;

// Checks one order and lists every reason it cannot be processed.
// An empty list means the order is valid.
public class OrderValidator
{
    // seenOrderIds holds the ids of orders that came earlier in the file,
    // so we can spot duplicates.
    public List<string> Validate(Order order, IReadOnlySet<string> seenOrderIds)
    {
        // Start with any type problems the reader already found.
        var reasons = new List<string>(order.ReadProblems);

        // Order id: must exist and must not repeat an earlier order.
        if (order.OrderId is null)
        {
            reasons.Add("order id is missing");
        }
        else if (seenOrderIds.Contains(order.OrderId))
        {
            reasons.Add($"duplicate order id '{order.OrderId}'");
        }

        // Customer name: must have at least one non-space character.
        if (string.IsNullOrWhiteSpace(order.CustomerName))
        {
            reasons.Add("customer name is missing or empty");
        }

        // Date: the reader leaves it null when missing or not a real yyyy-MM-dd date.
        if (order.OrderDate is null)
        {
            reasons.Add("order date is missing or not a valid yyyy-MM-dd date");
        }

        // Items: there must be at least one line (unless the reader already explained why).
        if (order.Items.Count == 0 && order.ReadProblems.Count == 0)
        {
            reasons.Add("order has no items");
        }

        // Check each line on its own.
        foreach (OrderItem item in order.Items)
        {
            AddItemReasons(item, reasons);
        }

        return reasons;
    }

    // Adds the reasons a single line is invalid.
    private static void AddItemReasons(OrderItem item, List<string> reasons)
    {
        // Every line needs a product name.
        if (string.IsNullOrWhiteSpace(item.ProductName))
        {
            reasons.Add($"{item.Label}: product name is missing");
        }

        // Null quantity was already reported by the reader, so only check real values.
        if (item.Quantity is int quantity && quantity <= 0)
        {
            reasons.Add($"{item.Label}: quantity must be more than 0 (was {quantity})");
        }

        // A price of 0 is allowed (free item), but a negative price is not.
        if (item.UnitPrice is decimal price && price < 0)
        {
            reasons.Add($"{item.Label}: unit price cannot be negative");
        }
    }
}
