using OrderProcessing.Core.Models;

namespace OrderProcessing.Tests;

// Small helpers that build test objects so each test stays short.
public static class TestData
{
    // A fixed date used by most tests.
    public static readonly DateOnly Day1 = new(2026, 11, 2);

    // One order line.
    public static OrderItem Item(int? quantity, decimal? unitPrice, string? productName = "Widget", int lineNumber = 1)
    {
        return new OrderItem
        {
            LineNumber = lineNumber,
            ProductName = productName,
            Quantity = quantity,
            UnitPrice = unitPrice,
        };
    }

    // A fully valid order with one cheap line. Tests change the part they care about.
    public static Order ValidOrder(string? orderId = "ORD-1", int position = 1)
    {
        return new Order
        {
            Position = position,
            OrderId = orderId,
            CustomerName = "Ama Mensah",
            OrderDate = Day1,
            Items = { Item(1, 10m) },
        };
    }

    // A valid order with exactly one line of the given quantity and price.
    public static Order OrderWithLine(int quantity, decimal unitPrice)
    {
        Order order = ValidOrder();
        order.Items.Clear();
        order.Items.Add(Item(quantity, unitPrice));
        return order;
    }

    // An already-priced order, for report tests. FinalTotal equals subtotal plus any fee.
    public static ProcessedOrder Processed(string id, string customer, DateOnly date, decimal subtotal, decimal fee = 0m)
    {
        var adjustments = new List<PriceAdjustment>();
        if (fee > 0)
        {
            adjustments.Add(new PriceAdjustment("Delivery fee", fee));
        }

        return new ProcessedOrder
        {
            OrderId = id,
            CustomerName = customer,
            OrderDate = date,
            Subtotal = subtotal,
            Adjustments = adjustments,
        };
    }
}

// A temporary folder that deletes itself when the test is finished.
public sealed class TempFolder : IDisposable
{
    // Creates a new, empty, uniquely named folder.
    public TempFolder()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "order-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    // Full path to the folder.
    public string Path { get; }

    // Builds a path to a file inside the folder.
    public string File(string name) => System.IO.Path.Combine(Path, name);

    // Removes the folder and everything in it.
    public void Dispose()
    {
        Directory.Delete(Path, recursive: true);
    }
}
