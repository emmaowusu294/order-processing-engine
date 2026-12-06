using OrderProcessing.Core.Models;
using OrderProcessing.Core.Reading;

namespace OrderProcessing.Tests;

// Tests for turning JSON into Order objects.
public class OrderReaderTests
{
    [Fact]
    public void ReadJson_ReadsEveryOrderEvenWhenOneIsBadlyTyped()
    {
        // Three orders: a good one, one with wrong types, and one that is not an object at all.
        string json = """
            [
              { "orderId": "A1", "customerName": "Ama", "orderDate": "2026-11-02",
                "items": [ { "productName": "Rice", "quantity": 3, "unitPrice": 12.75 } ] },
              { "OrderId": 1002, "CustomerName": "Kofi", "OrderDate": "2026-02-30",
                "Items": [ { "productName": "Oil", "quantity": "lots", "unitPrice": 5 } ] },
              42
            ]
            """;

        IReadOnlyList<Order> orders = new OrderReader().ReadJson(json);

        // All three are returned, in file order.
        Assert.Equal(3, orders.Count);
        Assert.Equal(new[] { 1, 2, 3 }, orders.Select(o => o.Position));

        // The good order has every field read correctly (decimal keeps exact cents).
        Order good = orders[0];
        Assert.Equal("A1", good.OrderId);
        Assert.Equal("Ama", good.CustomerName);
        Assert.Equal(new DateOnly(2026, 11, 2), good.OrderDate);
        Assert.Equal(3, good.Items[0].Quantity);
        Assert.Equal(12.75m, good.Items[0].UnitPrice);
        Assert.Empty(good.ReadProblems);

        // The second order: names are matched ignoring case, a number id is kept,
        // 30 February becomes "no date", and the text quantity is recorded as a problem.
        Order bad = orders[1];
        Assert.Equal("1002", bad.OrderId);
        Assert.Equal("Kofi", bad.CustomerName);
        Assert.Null(bad.OrderDate);
        Assert.Contains("item 1 (Oil): quantity is not a number", bad.ReadProblems);

        // The third "order" is just a number.
        Assert.Contains("order is not a JSON object", orders[2].ReadProblems);
    }

    [Theory]
    [InlineData("\"quantity\": \"five\", \"unitPrice\": 10", "quantity is not a number")]
    [InlineData("\"quantity\": 2.5, \"unitPrice\": 10", "quantity must be a whole number")]
    [InlineData("\"unitPrice\": 10", "quantity is missing")]
    [InlineData("\"quantity\": 2, \"unitPrice\": \"abc\"", "unit price is not a number")]
    [InlineData("\"quantity\": 2, \"unitPrice\": true", "unit price is not a number")]
    [InlineData("\"quantity\": 2", "unit price is missing")]
    public void ReadJson_RecordsQuantityOrPriceThatIsNotANumber(string itemFields, string expectedProblem)
    {
        // Build one order whose single item has the fields under test.
        string json = $$"""
            [ { "orderId": "A1", "customerName": "Ama", "orderDate": "2026-11-02",
                "items": [ { "productName": "Rice", {{itemFields}} } ] } ]
            """;

        Order order = Assert.Single(new OrderReader().ReadJson(json));

        string problem = Assert.Single(order.ReadProblems);
        Assert.Equal($"item 1 (Rice): {expectedProblem}", problem);
    }

    [Theory]
    [InlineData(null, "Input file not found")]                 // no file at all
    [InlineData("{ this is not json", "not valid JSON")]        // broken JSON
    [InlineData("{ \"orderId\": \"A1\" }", "JSON array")]      // valid JSON but not a list
    public void ReadFile_ThrowsClearErrorForMissingOrInvalidFile(string? fileContent, string expectedMessage)
    {
        using var temp = new TempFolder();
        string path = temp.File("orders.json");

        // Only create the file when there is content to write.
        if (fileContent is not null)
        {
            File.WriteAllText(path, fileContent);
        }

        var error = Assert.Throws<OrderFileException>(() => new OrderReader().ReadFile(path));
        Assert.Contains(expectedMessage, error.Message);
    }
}
