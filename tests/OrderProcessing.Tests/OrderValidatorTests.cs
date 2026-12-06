using OrderProcessing.Core.Models;
using OrderProcessing.Core.Validation;

namespace OrderProcessing.Tests;

// Tests that the validator spots every kind of bad data, and accepts good data.
public class OrderValidatorTests
{
    [Theory]
    [InlineData("empty-name", "customer name is missing or empty")]
    [InlineData("blank-name", "customer name is missing or empty")]
    [InlineData("missing-date", "order date is missing")]
    [InlineData("no-items", "order has no items")]
    [InlineData("zero-quantity", "quantity must be more than 0")]
    [InlineData("negative-quantity", "quantity must be more than 0")]
    [InlineData("negative-price", "unit price cannot be negative")]
    [InlineData("missing-id", "order id is missing")]
    [InlineData("missing-product", "product name is missing")]
    [InlineData("duplicate-id", "duplicate order id 'ORD-1'")]
    [InlineData("reader-problem", "unit price is not a number")]
    public void Validate_ReturnsReasonForEachKindOfBadData(string problem, string expectedReason)
    {
        // Arrange: start from a good order and break one thing.
        Order order = TestData.ValidOrder();
        var seenIds = new HashSet<string>();

        switch (problem)
        {
            case "empty-name": order.CustomerName = ""; break;
            case "blank-name": order.CustomerName = "   "; break;
            case "missing-date": order.OrderDate = null; break;
            case "no-items": order.Items.Clear(); break;
            case "zero-quantity": order.Items[0].Quantity = 0; break;
            case "negative-quantity": order.Items[0].Quantity = -3; break;
            case "negative-price": order.Items[0].UnitPrice = -1m; break;
            case "missing-id": order.OrderId = null; break;
            case "missing-product": order.Items[0].ProductName = null; break;
            case "duplicate-id": seenIds.Add("ORD-1"); break;
            case "reader-problem": order.ReadProblems.Add("item 1 (Widget): unit price is not a number"); break;
        }

        // Act
        List<string> reasons = new OrderValidator().Validate(order, seenIds);

        // Assert: exactly one reason, and it is the one we expect.
        string reason = Assert.Single(reasons);
        Assert.Contains(expectedReason, reason);
    }

    [Theory]
    [InlineData(1, 0.00)]       // a free item (price 0) is allowed
    [InlineData(1, 0.01)]
    [InlineData(500, 999.99)]   // large values are fine
    public void Validate_AcceptsGoodOrders(int quantity, double unitPrice)
    {
        Order order = TestData.OrderWithLine(quantity, (decimal)unitPrice);

        List<string> reasons = new OrderValidator().Validate(order, new HashSet<string>());

        Assert.Empty(reasons);
    }
}
