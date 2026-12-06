namespace OrderProcessing.Core.Models;

// A valid order after pricing: the original lines plus all the money figures.
public class ProcessedOrder
{
    // The order id (always present for a processed order).
    public string OrderId { get; init; } = "";

    // The customer's name, with extra spaces trimmed.
    public string CustomerName { get; init; } = "";

    // The day the order was placed.
    public DateOnly OrderDate { get; init; }

    // The order lines, unchanged from the input.
    public IReadOnlyList<OrderItem> Items { get; init; } = new List<OrderItem>();

    // Sum of all line totals before any discount or fee.
    public decimal Subtotal { get; init; }

    // Every discount and fee the pricing rules added, in the order they were applied.
    public IReadOnlyList<PriceAdjustment> Adjustments { get; init; } = new List<PriceAdjustment>();

    // Total of all discounts as a positive number (e.g. 12.50 means GHS 12.50 off).
    public decimal DiscountTotal => -Adjustments.Where(a => a.IsDiscount).Sum(a => a.Amount);

    // Total of all fees (e.g. the delivery fee).
    public decimal FeeTotal => Adjustments.Where(a => !a.IsDiscount).Sum(a => a.Amount);

    // What the customer pays: subtotal - discounts + fees.
    public decimal FinalTotal => Subtotal - DiscountTotal + FeeTotal;
}
