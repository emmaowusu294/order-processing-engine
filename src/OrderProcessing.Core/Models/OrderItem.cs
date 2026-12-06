namespace OrderProcessing.Core.Models;

// One line of an order: which product, how many, and the price of one unit.
public class OrderItem
{
    // Where this line sits inside its order, starting at 1.
    public int LineNumber { get; set; }

    // The product name as written in the file (null if it was missing).
    public string? ProductName { get; set; }

    // How many units were ordered (null if missing or not a whole number).
    public int? Quantity { get; set; }

    // The price of a single unit in GHS (null if missing or not a number).
    public decimal? UnitPrice { get; set; }

    // Quantity x unit price. Missing values count as 0 so this never throws.
    public decimal LineTotal => (Quantity ?? 0) * (UnitPrice ?? 0m);

    // A short name for this line used in error messages, e.g. "item 2 (Rice)".
    public string Label => string.IsNullOrWhiteSpace(ProductName)
        ? $"item {LineNumber}"
        : $"item {LineNumber} ({ProductName.Trim()})";
}
