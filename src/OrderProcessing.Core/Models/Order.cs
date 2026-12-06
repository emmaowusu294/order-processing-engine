namespace OrderProcessing.Core.Models;

// One order exactly as it was read from the JSON file (it may still contain bad data).
public class Order
{
    // Where this order sits in the file, starting at 1. Helps find bad orders later.
    public int Position { get; set; }

    // The order's id (null if it was missing).
    public string? OrderId { get; set; }

    // Who placed the order (null if it was missing or not text).
    public string? CustomerName { get; set; }

    // The day of the order (null if it was missing or not a valid yyyy-MM-dd date).
    public DateOnly? OrderDate { get; set; }

    // The lines of the order. Never null, but may be empty.
    public List<OrderItem> Items { get; set; } = new();

    // Problems the reader found while turning JSON into this order,
    // for example a price written as text instead of a number.
    public List<string> ReadProblems { get; set; } = new();
}
